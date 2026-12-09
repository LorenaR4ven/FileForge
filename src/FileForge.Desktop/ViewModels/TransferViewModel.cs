using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileForge.Core.Models;
using FileForge.Core.Transfers;
using FileForge.Desktop.Models;
using FileForge.Desktop.Services;

namespace FileForge.Desktop.ViewModels;

public sealed record TransferDisplayRow(string Name, string Source, string Destination, string Status, string Size, string Message)
{
    public static TransferDisplayRow From(TransferItem item) => new(item.Name, item.Source, item.Destination, item.ActionText, item.Size is { } size ? $"{size:N0} B" : "—", item.Message);
    public static TransferDisplayRow From(TransferItemResult result) => new(result.Item.Name, result.Item.Source, result.Destination, result.Outcome.ToString(), result.Item.Size is { } size ? $"{size:N0} B" : "—", result.Message);
}
public sealed class TransferViewModel : ObservableObject, IDisposable
{
    private readonly ITransferPlanner planner;
    private readonly ITransferExecutor executor;
    private readonly ResultsViewModel selection;
    private readonly string sourceRoot;
    private readonly string[] orderedTerms;
    private readonly IResultActions actions;
    private readonly Func<int, bool> confirmReplacement;
    private readonly ConflictResolver resolve;
    private CancellationTokenSource? cancellation;
    private string destination = "", message = "Choose a destination, then preview. Preview never creates files or folders.", progressText = "", rowFilter = "All";
    private bool quickCopy;
    public bool QuickCopy {get=>quickCopy;set {if(!SetProperty(ref quickCopy,value))return;if(value){Organization=FolderOrganization.SingleFolder;Policy=ConflictPolicy.Skip;}OnPropertyChanged(nameof(AdvancedCopy));OnPropertyChanged(nameof(PreviewLabel));Invalidate();}}
    public bool AdvancedCopy=>!QuickCopy;
    public bool ShowDetails=>!QuickCopy||HasReport||allRows.Count>0;
    public string DetailsRowHeight=>ShowDetails?"*":"0";
    public double PreferredMinimumHeight=>ShowDetails?600:420;
    public double PreferredWindowHeight=>ShowDetails?740:500;
    private void NotifyDetails(){OnPropertyChanged(nameof(PreferredMinimumHeight));OnPropertyChanged(nameof(PreferredWindowHeight));OnPropertyChanged(nameof(DetailsRowHeight));OnPropertyChanged(nameof(ShowDetails));}
    public string PreviewLabel=>QuickCopy?"Prepare quick copy":"Preview operation";
    private bool visibleOnly, isBusy, cancelling;
    private FolderOrganization organization;
    private ConflictPolicy policy;
    private TransferPlan? plan;
    private TransferReport? report;
    private long revision;
    private double progressPercent;
    private IReadOnlyList<TransferDisplayRow> allRows = Array.Empty<TransferDisplayRow>();
    public TransferViewModel(ITransferPlanner planner, ITransferExecutor executor, ResultsViewModel selection, string executedSource,
        IEnumerable<string> terms, IResultActions actions, Func<int, bool> confirmReplacement, ConflictResolver resolve)
    {
        visibleOnly=selection.HasFilters;
        this.planner = planner; this.executor = executor; this.selection = selection; sourceRoot = executedSource;
        orderedTerms = terms.ToArray(); this.actions = actions; this.confirmReplacement = confirmReplacement; this.resolve = resolve;
        PreviewCommand = new(PreviewAsync, () => !IsBusy && !HasReport && selection.HasSelection && Destination.Length > 0);
        ExecuteCommand = new(ExecuteAsync, () => !IsBusy && !HasReport && Plan?.CanExecute == true);
        CancelCommand = new(() => { IsCancelling = true; cancellation?.Cancel(); }, () => IsBusy && !IsCancelling);
        CopyReportCommand = new(() => Shell(() => actions.CopyText(Report!.ToText())), () => HasReport);
        OpenDestinationCommand = new(() => Shell(() => actions.Open(new("Destination", Report!.Destination, "", "", EntryType.Directory, null, null, Array.Empty<string>()))), () => HasReport);
        selection.SelectionChanged += SelectionChanged;
    }
    public string Destination { get => destination; set { if (SetProperty(ref destination, value)) Invalidate(); } }
    public bool VisibleOnly { get => visibleOnly; set { if (SetProperty(ref visibleOnly, value)) { Invalidate(); NotifySelection(); } } }
    public FolderOrganization Organization { get => organization; set { if (SetProperty(ref organization, value)) Invalidate(); } }
    public ConflictPolicy Policy { get => policy; set { if (SetProperty(ref policy, value)) Invalidate(); } }
    public IReadOnlyList<Choice<FolderOrganization>> Organizations => new[]
    {
        new Choice<FolderOrganization>(FolderOrganization.SingleFolder, "Single folder"), new(FolderOrganization.SearchTerm, "Group by search term"),
        new(FolderOrganization.OriginalStructure, "Preserve original structure")
    }.Concat(CanGroupByExtension ? new[] { new Choice<FolderOrganization>(FolderOrganization.Extension, "Group by extension") } : Array.Empty<Choice<FolderOrganization>>()).ToArray();
    public IReadOnlyList<Choice<ConflictPolicy>> Policies { get; } = new[]
    {
        new Choice<ConflictPolicy>(ConflictPolicy.Skip, "Skip existing files"), new(ConflictPolicy.KeepBoth, "Keep both"),
        new(ConflictPolicy.Ask, "Ask"), new(ConflictPolicy.Replace, "Replace existing files")
    };
    public bool CanGroupByExtension => !selection.SelectedResults(VisibleOnly).Any(x => x.Type == EntryType.Directory);
    public string ExtensionExplanation => CanGroupByExtension ? "" : "Group by extension is unavailable when folders are selected.";
    public string SelectionSummary
    {
        get
        {
            var chosen = selection.SelectedResults(VisibleOnly);
            var files = chosen.Count(x => x.Type == EntryType.File); var folders = chosen.Count - files;
            var known = chosen.Where(x => x.Type == EntryType.File && x.Size is not null).Sum(x => x.Size!.Value);
            var estimate = folders > 0 || chosen.Any(x => x.Type == EntryType.File && x.Size is null) ? "Size determined during preview" : $"Estimated: {known:N0} B";
            return $"{files:N0} files · {folders:N0} folders · {chosen.SelectMany(x => x.MatchedTerms).Distinct(StringComparer.Ordinal).Count():N0} associated terms · {estimate}";
        }
    }
    public string HiddenSelectionWarning => selection.HiddenSelected == 0 ? "" : $"{selection.HiddenSelected:N0} selected item(s) are hidden by filters. Choose all selected or visible selected only before preview.";
    public bool IsBusy { get => isBusy; private set { SetProperty(ref isBusy, value); OnPropertyChanged(nameof(CanConfigure)); NotifyCommands(); } }
    public bool IsCancelling { get => cancelling; private set { SetProperty(ref cancelling, value); OnPropertyChanged(nameof(BusyState)); CancelCommand.NotifyCanExecuteChanged(); } }
    public string BusyState => IsCancelling ? "Cancelling — waiting for the service" : HasReport ? StatusText(Report!.Status) : IsBusy ? "Working" : "Ready";
    public bool CanConfigure => !IsBusy && !HasReport;
    public bool HasReport => Report is not null;
    public TransferPlan? Plan { get => plan; private set { SetProperty(ref plan, value); OnPropertyChanged(nameof(PlanSummary)); OnPropertyChanged(nameof(CopyLabel)); NotifyCommands(); } }
    public TransferReport? Report { get => report; private set { SetProperty(ref report, value); OnPropertyChanged(nameof(HasReport)); OnPropertyChanged(nameof(PlanSummary)); OnPropertyChanged(nameof(CanConfigure)); OnPropertyChanged(nameof(BusyState));NotifyDetails(); NotifyCommands(); } }
    public string Message { get => message; private set => SetProperty(ref message, value); }
    public string ProgressText { get => progressText; private set => SetProperty(ref progressText, value); }
    public double ProgressPercent { get => progressPercent; private set => SetProperty(ref progressPercent, value); }
    public string PlanSummary => HasReport ? "Transfer report" : Plan is null ? "Preview required" : string.Join(" · ", Plan.Items.GroupBy(x => x.ActionText).Select(x => $"{x.Count():N0} {x.Key}")) + $" · Estimated file bytes: {Plan.EstimatedBytes:N0}";
    public string CopyLabel => $"Copy files ({Plan?.Items.Count(x => x.Action is PlannedAction.ReadyToCopy or PlannedAction.Rename or PlannedAction.Replace or PlannedAction.Conflict) ?? 0:N0})";
    public IReadOnlyList<string> RowFilters { get; } = new[] { "All", "Conflicts", "Skipped", "Failures", "Not processed", "Copied" };
    public string RowFilter { get => rowFilter; set { if (SetProperty(ref rowFilter, value)) FilterRows(); } }
    public BatchCollection<TransferDisplayRow> Rows { get; } = new();
    public AsyncRelayCommand PreviewCommand { get; }
    public AsyncRelayCommand ExecuteCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand CopyReportCommand { get; }
    public RelayCommand OpenDestinationCommand { get; }
    public async Task PreviewAsync()
    {
        if (IsBusy || HasReport) return;
        var version = revision;
        cancellation = new(); IsBusy = true; IsCancelling = false; Plan = null; allRows = Array.Empty<TransferDisplayRow>(); FilterRows();
        try
        {
            var snapshot = new TransferRequest(sourceRoot, selection.SelectedResults(VisibleOnly), orderedTerms, Destination, Organization, Policy);
            var result = await planner.PlanAsync(snapshot, cancellation.Token);
            if (version != revision) { Message = "Selection or settings changed during preview. Generate a new preview."; return; }
            Plan = result; allRows = QuickCopy?result.Items.Where(x=>x.Action is PlannedAction.Unavailable or PlannedAction.InvalidDestination).Select(TransferDisplayRow.From).ToArray():result.Items.Select(TransferDisplayRow.From).ToArray(); FilterRows();
            Message = string.Join("\n", result.Warnings) + (QuickCopy?"\nReview counts and warnings. Uncheck Quick Copy to prepare a detailed preview. Original names and Skip are used; Copy files confirms execution.":"\nReview every conflict and warning before Copy files. Completed copies/replacements are retained if cancelled; no rollback.");
        }
        catch (OperationCanceledException) { Message = "Preview cancelled. No destination changes were made."; }
        catch (Exception ex) { Message = "Could not preview: " + ex.Message; }
        finally { cancellation.Dispose(); cancellation = null; IsBusy = false; IsCancelling = false; OnPropertyChanged(nameof(BusyState)); }
    }
    public async Task ExecuteAsync()
    {
        if (IsBusy || HasReport || Plan?.CanExecute != true) return;
        var snapshot = Plan;
        var approved = Policy != ConflictPolicy.Replace || confirmReplacement(snapshot.PotentialReplacements);
        if (!approved) { Message = "Replacement was not confirmed. No files copied."; return; }
        // Confirmation may pump messages; reject changes made while it was displayed.
        if (!ReferenceEquals(snapshot, Plan)) { Message = "Preview changed. Generate a new preview."; return; }
        cancellation = new(); IsBusy = true; IsCancelling = false;
        var progress = new Progress<TransferProgress>(value =>
        {
            if (!IsBusy) return;
            ProgressPercent = value.Total == 0 ? 0 : 100d * value.Processed / value.Total;
            ProgressText = $"{value.Processed:N0}/{value.Total:N0} items · {value.SuccessfulFiles:N0} copied · {value.Failed:N0} failed · {value.Skipped:N0} skipped\n" +
                $"{value.CurrentFile}\nFile: {value.CurrentBytes:N0}/{(value.CurrentTotal is { } size ? size.ToString("N0") : "unknown")} B · Written: {value.BytesWritten:N0} B · Elapsed: {value.Elapsed:hh\\:mm\\:ss}" +
                (value.BytesPerSecond is { } speed ? $" · {speed / 1048576:F2} MiB/s" : "");
        });
        try
        {
            Report = await executor.ExecuteAsync(snapshot, approved, resolve, progress, cancellation.Token);
            allRows = Report.Items.Select(TransferDisplayRow.From).ToArray(); FilterRows();
            Message = $"{StatusText(Report.Status)} · Planned: {Report.TotalPlanned:N0} · Files copied: {Report.FilesCopied:N0} · Folders created: {Report.DirectoriesCreated:N0}\n" +
                $"Skipped: {Report.Skipped:N0} · Renamed: {Report.Renamed:N0} · Replaced: {Report.Replaced:N0} · Failures: {Report.Failures:N0} · Not processed: {Report.NotProcessed:N0}\n" +
                $"Bytes written: {Report.BytesWritten:N0} (includes incomplete temporary writes) · Elapsed: {Report.Elapsed:hh\\:mm\\:ss} · No automatic rollback.";
            ProgressPercent = 100d * (Report.TotalPlanned - Report.NotProcessed) / Math.Max(1, Report.TotalPlanned);
        }
        catch (Exception ex) { Message = "Copy could not finish: " + ex.Message + " Generate a fresh preview before retrying."; }
        finally { Plan = null; cancellation.Dispose(); cancellation = null; IsBusy = false; IsCancelling = false; OnPropertyChanged(nameof(BusyState)); }
    }
    private void SelectionChanged()
    {
        if (!IsBusy) Invalidate(); else revision++;
        NotifySelection();
        if (!CanGroupByExtension && Organization == FolderOrganization.Extension) Organization = FolderOrganization.SingleFolder;
    }
    private void NotifySelection()
    {
        foreach (var name in new[] { nameof(SelectionSummary), nameof(HiddenSelectionWarning), nameof(CanGroupByExtension), nameof(Organizations), nameof(ExtensionExplanation) }) OnPropertyChanged(name);
        NotifyCommands();
    }
    private void Invalidate()
    {
        revision++; Plan = null;
        if (!HasReport) { allRows = Array.Empty<TransferDisplayRow>(); FilterRows(); Message = "Settings/selection changed. Generate a fresh preview before copying."; }
        NotifyCommands();
    }
    private void FilterRows() { Rows.ReplaceWith(allRows.Where(x => RowFilter switch
    {
        "Conflicts" => x.Status is "Conflict" or "Unavailable" or "Invalid destination",
        "Skipped" => x.Status is "Skip" or "Skipped",
        "Failures" => x.Status == "Failed", "Not processed" => x.Status == "NotProcessed",
        "Copied" => x.Status is "Copied" or "Renamed" or "Replaced", _ => true
    }));NotifyDetails(); }
    private void NotifyCommands() { PreviewCommand.NotifyCanExecuteChanged(); ExecuteCommand.NotifyCanExecuteChanged(); CancelCommand.NotifyCanExecuteChanged(); CopyReportCommand.NotifyCanExecuteChanged(); OpenDestinationCommand.NotifyCanExecuteChanged(); }
    private void Shell(Action action) { try { action(); } catch (Exception ex) { Message = "Windows action failed: " + ex.Message; } }
    private static string StatusText(TransferStatus status) => status == TransferStatus.CompletedWithWarnings ? "Completed with warnings" : status.ToString();
    public void Dispose() { selection.SelectionChanged -= SelectionChanged; cancellation?.Cancel(); }
}