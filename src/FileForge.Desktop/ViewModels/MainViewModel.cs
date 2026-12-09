using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileForge.Core.Contracts;
using FileForge.Core.Models;
using FileForge.Desktop.Models;
using FileForge.Desktop.Services;

namespace FileForge.Desktop.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly BufferedSearchRunner runner;
    private readonly ISourceValidator validator;
    private CancellationTokenSource? cancellation;
    private bool isBusy, configurationChanged;
    private OperationState state = OperationState.Ready;
    private string message = "", executedDescription = "Choose a folder and enter your search terms.";
    private SearchReport? report;
    private long inspected;
    private int progressErrors;
    private TimeSpan elapsed;
    public SearchConfigurationViewModel Configuration { get; } = new();
    public WorkspaceViewModel Workspace { get; } = new();
    public string VersionText => "FileForge " + System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(typeof(App).Assembly)?.InformationalVersion.Split('+')[0];
    private bool messageSuccess;
    public bool MessageSuccess {get=>messageSuccess;private set=>SetProperty(ref messageSuccess,value);}
    public bool HasSearch => ExecutedRequest is not null;
    public string ExecutedDetails { get; private set; } = "No search has been executed.";
    public ResultsViewModel Results { get; }
    public BatchCollection<ErrorItem> Errors { get; } = new();
    public SearchRequest? ExecutedRequest { get; private set; }
    public SearchReport? Report { get => report; private set { SetProperty(ref report, value); NotifySummary(); } }
    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (!SetProperty(ref isBusy, value)) return;
            Results.OperationsEnabled = !value; OnPropertyChanged(nameof(IsIdle)); SearchCommand.NotifyCanExecuteChanged(); CancelCommand.NotifyCanExecuteChanged();
        }
    }
    public bool IsIdle => !IsBusy;
    public bool ConfigurationChanged { get => configurationChanged; private set => SetProperty(ref configurationChanged, value); }
    public OperationState State
    {
        get => state;
        private set { if (SetProperty(ref state, value)) { OnPropertyChanged(nameof(StateText)); CancelCommand.NotifyCanExecuteChanged(); } }
    }
    public string StateText => State switch
    {
        OperationState.CompletedWithWarnings => "Completed with warnings", OperationState.NoResults => "No results", _ => State.ToString()
    };
    public string Message { get => message; private set { MessageSuccess=false; SetProperty(ref message, value); OnPropertyChanged(nameof(HasMessage)); } }
    public bool HasMessage => Message.Length > 0;
    public string ExecutedDescription { get => executedDescription; private set => SetProperty(ref executedDescription, value); }
    public long Inspected { get => inspected; private set => SetProperty(ref inspected, value); }
    public TimeSpan Elapsed { get => elapsed; private set { SetProperty(ref elapsed, value); OnPropertyChanged(nameof(ElapsedText)); } }
    public string ElapsedText => Elapsed.TotalHours >= 1 ? Elapsed.ToString(@"hh\:mm\:ss") : Elapsed.ToString(@"mm\:ss\.f");
    public int FoundTerms => Report?.Summary.FoundTerms ?? Results.Groups.Count(x => x.Items.Count > 0);
    public int MissingTerms => Report?.Summary.NotFoundTerms ?? 0;
    public int UnresolvedTerms => Report?.Summary.UnresolvedTerms ??
        (State is OperationState.Failed or OperationState.Cancelled ? Results.Groups.Count(x => x.Items.Count == 0) : 0);
    public int UniqueFiles => Report?.Summary.UniqueFiles ?? Results.AllResults.Count(x => x.Type == EntryType.File);
    public int UniqueFolders => Report?.Summary.UniqueDirectories ?? Results.AllResults.Count(x => x.Type == EntryType.Directory);
    public int ErrorCount => Report?.Summary.Errors ?? Math.Max(progressErrors, Errors.Count);
    public bool HasErrors => ErrorCount > 0 || Report?.FilteredOutCount>0;
    public bool HasUnresolved => UnresolvedTerms > 0;
    public bool HasFolders => UniqueFolders > 0;
    public string CountContext => IsBusy ? "Partial counts · search in progress" : "Search totals · independent of display filters";
    public string SummaryTooltip => CountContext + "\n\n" + ExecutedDetails;
    public AsyncRelayCommand SearchCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand CopyDiagnosticsCommand { get; }
    public event Action? Finished;

    public MainViewModel(IFileSearchEngine engine, IUiDispatcher dispatcher, ISourceValidator validator, IResultActions actions)
    {
        runner = new(engine, dispatcher); this.validator = validator;
        Results = new(actions);
        Results.ActionFailed += error => Message = error;
        Results.ActionSucceeded += info => { Message=info;MessageSuccess=true; };
        Configuration.Changed += () =>
        {
            if (ExecutedRequest is not null && !IsBusy) ConfigurationChanged = true;
        };
        SearchCommand = new(SearchAsync, () => !IsBusy);
        CancelCommand = new(Cancel, () => IsBusy && State != OperationState.Cancelling);
        CopyDiagnosticsCommand = new(() =>
        {
            try { actions.CopyText(string.Join("\n\n", Errors.Select(x => x.ToString()))); }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
            { Message = "Could not copy diagnostics: " + ex.Message; }
        });
    }

    public async Task ApplyStartupAsync(StartupRequest request)
    {
        if (request.Error is not null) { Message = request.Error; return; }
        if (request.Source is null) return;
        Configuration.SourcePath = request.Source;
        try
        {
            // Provider calls remain off-dispatcher. Startup never scans or changes the folder.
            var error = await validator.ValidateAsync(request.Source, CancellationToken.None);
            if (error is not null && Configuration.SourcePath == request.Source && ExecutedRequest is null && !IsBusy) Message = error + " No search was started; choose another location if needed.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { if (ExecutedRequest is null && !IsBusy && Configuration.SourcePath == request.Source) Message = "Cannot validate launch source: " + ex.Message + " Choose another location."; }
    }
    public async Task SearchAsync()
    {
        if (IsBusy) return;
        var request = Configuration.Snapshot();
        IsBusy = true; State = OperationState.Searching;
        ConfigurationChanged = false; Message = ""; Errors.Clear(); Report = null;
        progressErrors = 0; Inspected = 0; Elapsed = TimeSpan.Zero;
        ExecutedRequest = request;
        OnPropertyChanged(nameof(HasSearch));
        ExecutedDetails = $"Location: {request.SourcePath}\nMode: {request.Options.Mode} · Target: {request.Options.ResultTypes}\n" +
            $"Terms: {string.Join(", ", request.Terms.Take(10))}{(request.Terms.Count > 10 ? $" … ({request.Terms.Count} inputs)" : "")}\n" +
            $"Extensions: {(request.Options.Extensions.Count == 0 ? "All" : string.Join(", ", request.Options.Extensions))}\n" +
            $"Subfolders: {request.Options.Recursive} · Case sensitive: {request.Options.CaseSensitive}\nIgnore accents: {request.Options.NormalizeAccents} · Hidden: {request.Options.IncludeHidden}\n" +
            $"Exact includes extension: {request.Options.ExactIncludesExtension} · Regex timeout: {request.Options.RegexTimeout.TotalMilliseconds} ms";
        OnPropertyChanged(nameof(ExecutedDetails));
        ExecutedDescription = $"{request.SourcePath} · {request.Options.Mode} · {request.Options.ResultTypes}";
        Results.Begin(request, Configuration.IsBulk);
        cancellation = new();
        NotifySummary();
        try
        {
            var validation = await Task.Run(() => SearchConfigurationViewModel.Validate(request), cancellation.Token);
            if (validation is null) validation = await validator.ValidateAsync(request.SourcePath, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (validation is not null)
            {
                Message = validation;
                Errors.Add(new(request.SourcePath, "InvalidRequest", validation, "Search did not start; no absence claims can be made."));
                State = OperationState.Failed;
                return;
            }
            var completed = await runner.RunAsync(request, batch => { Results.AddBatch(batch); NotifySummary(); }, progress =>
            {
                Inspected = progress.InspectedElements; Elapsed = progress.Elapsed;
                progressErrors = progress.Errors; NotifySummary();
            }, cancellation.Token);
            Report = completed;
            Results.Complete(completed);
            Errors.ReplaceWith(completed.Errors.Select(ErrorItem.From).Concat(completed.Exclusions.Select(x=>new ErrorItem(x.Path,"Filtered out",x.Reason,"Excluded by search options; source unchanged. Terms: "+string.Join(", ",x.Terms)))));
            Inspected = completed.Summary.InspectedElements; Elapsed = completed.Summary.Duration;
            State = completed.Summary.Status switch
            {
                SearchStatus.Cancelled => OperationState.Cancelled,
                SearchStatus.InvalidRequest => OperationState.Failed,
                SearchStatus.CompletedWithErrors => OperationState.CompletedWithWarnings,
                _ => completed.Results.Count == 0 ? OperationState.NoResults : OperationState.Completed
            };
            if (State == OperationState.Failed) Message = completed.Errors.FirstOrDefault()?.Message ?? "Search failed.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { State = OperationState.Cancelled; Message = "Cancelled before source validation completed."; }
        catch (Exception ex)
        {
            State = OperationState.Failed; Message = "Search failed: " + ex.Message;
            Errors.Add(new(request.SourcePath, ex.GetType().Name, ex.Message, "Search is incomplete; unmatched terms remain unresolved."));
        }
        finally
        {
            cancellation.Dispose(); cancellation = null;
            IsBusy = false; NotifySummary(); Finished?.Invoke();
        }
    }
    private void Cancel()
    {
        if (!IsBusy || cancellation is null) return;
        State = OperationState.Cancelling;
        cancellation.Cancel();
    }
    private void NotifySummary()
    {
        foreach (var property in new[] { nameof(FoundTerms), nameof(MissingTerms), nameof(UnresolvedTerms), nameof(UniqueFiles),
            nameof(UniqueFolders), nameof(ErrorCount), nameof(HasErrors), nameof(HasUnresolved), nameof(HasFolders), nameof(CountContext), nameof(SummaryTooltip) })
            OnPropertyChanged(property);
    }
}
