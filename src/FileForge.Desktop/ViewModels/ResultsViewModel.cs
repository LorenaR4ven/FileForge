using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileForge.Core.Models;
using FileForge.Core.Matching;
using FileForge.Core.Validation;
using FileForge.Desktop.Models;
using FileForge.Desktop.Services;

namespace FileForge.Desktop.ViewModels;

public sealed class ResultsViewModel : ObservableObject
{
    private readonly Dictionary<string, ResultItemViewModel> byPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ResultGroupViewModel> byTerm = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TermOutcome> outcomes = new(StringComparer.Ordinal);
    private bool batchSelection, projecting, grouped;
    private bool filterPanelOpen;
    private int searchExcluded;
    private SearchOptions executedOptions=new();
    private string filterError="";private bool showThumbnails,includeHiddenClipboard;
    public string FilterError {get=>filterError;private set {if(SetProperty(ref filterError,value))NotifyCopyCommands();}}
    public NameFiltersViewModel NameFilters {get;}=new();
    public ExtensionFiltersViewModel ExtensionFilters {get;}=new();
    public ExtensionSelectorViewModel IncludedExtensions=>ExtensionFilters.Include;
    public ExtensionSelectorViewModel ExcludedExtensions=>ExtensionFilters.Exclude;
    public bool ShowThumbnails {get=>showThumbnails;set=>SetProperty(ref showThumbnails,value);}
    public bool IncludeHiddenClipboard {get=>includeHiddenClipboard;set=>SetProperty(ref includeHiddenClipboard,value);}
    public RelayCommand RemoveHiddenSelectionCommand {get;}
    private string? selectionAnchor;
    private int selectedFiles, selectedFolders, hiddenSelected;
    private string filterName = "", filterTerm = "";
    private OutcomeFilter outcomeFilter;
    private EntryFilter entryFilter;
    private HashSet<string> visiblePaths = new(StringComparer.OrdinalIgnoreCase);
    public BatchCollection<ResultItemViewModel> VisibleResults { get; } = new();
    public BatchCollection<object> GroupedRows { get; } = new();
    public BatchCollection<ResultGroupViewModel> UnmatchedGroups { get; } = new();
    public BatchCollection<ExtensionFilterViewModel> FilterExtensions { get; } = new();
    public IReadOnlyCollection<ResultItemViewModel> AllResults => byPath.Values;
    public IReadOnlyCollection<ResultGroupViewModel> Groups => byTerm.Values;
    public bool IsProjecting => projecting;
    public bool IsGrouped { get => grouped; set { if (SetProperty(ref grouped, value)) { OnPropertyChanged(nameof(IsList)); OnPropertyChanged(nameof(ShowUnmatched)); } } }
    public bool IsList { get => !IsGrouped; set => IsGrouped = !value; }
    public string FilterName { get => filterName; set { if (SetProperty(ref filterName, value)) ApplyFilters(); } }
    public string FilterTerm { get => filterTerm; set { if (SetProperty(ref filterTerm, value)) ApplyFilters(); } }
    public OutcomeFilter OutcomeFilter { get => outcomeFilter; set { if (SetProperty(ref outcomeFilter, value)) ApplyFilters(); } }
    public EntryFilter EntryFilter { get => entryFilter; set { if (SetProperty(ref entryFilter, value)) ApplyFilters(); } }
    public bool IsFilterPanelOpen { get => filterPanelOpen; set => SetProperty(ref filterPanelOpen, value); }
    public bool HasAdvancedFilters => NameFilters.HasFilters || IncludedExtensions.HasSelection || ExcludedExtensions.HasSelection ||  FilterTerm.Length > 0 || OutcomeFilter != Models.OutcomeFilter.All || EntryFilter != Models.EntryFilter.All || FilterExtensions.Any(x => x.IsSelected);
    public bool HasFilters => FilterName.Length > 0 || HasAdvancedFilters;
    public string AdvancedFilterSummary => HasAdvancedFilters ? "Active" : "";
    public int SelectedFiles => selectedFiles;
    public int SelectedFolders => selectedFolders;
    public int HiddenSelected => hiddenSelected;
    public bool HasSelection => selectedFiles + selectedFolders > 0;
    public string SelectionSummary => !HasSelection ? "" :
        (SelectedFiles > 0 ? $"{SelectedFiles:N0} {(SelectedFiles == 1 ? "file" : "files")}" : "") +
        (SelectedFiles > 0 && SelectedFolders > 0 ? " + " : "") +
        (SelectedFolders > 0 ? $"{SelectedFolders:N0} {(SelectedFolders == 1 ? "folder" : "folders")}" : "") +
        " selected" + (HiddenSelected > 0 ? $" · {HiddenSelected:N0} hidden by filters" : "");
    public string VisibilitySummary => $"{VisibleResults.Count:N0} of {byPath.Count:N0} unique results visible · {byPath.Count-VisibleResults.Count:N0} filtered out"+(searchExcluded>0?$" · {searchExcluded:N0} excluded by search options":"");
    public bool HasUnmatched => UnmatchedGroups.Count > 0;
    public bool ShowUnmatched => IsList && HasUnmatched;
    public bool HasRows => GroupedRows.Count > 0 || VisibleResults.Count > 0;
    public IReadOnlyList<Choice<OutcomeFilter>> OutcomeFilters { get; } = new[]
    {
        new Choice<OutcomeFilter>(Models.OutcomeFilter.All, "All outcomes"), new(Models.OutcomeFilter.Found, "Found"),
        new(Models.OutcomeFilter.Missing, "Missing"), new(Models.OutcomeFilter.MultipleMatches, "Multiple matches"), new(Models.OutcomeFilter.Unresolved, "Unresolved"), new(Models.OutcomeFilter.FilteredOut,"Filtered out")
    };
    public IReadOnlyList<Choice<EntryFilter>> EntryFilters { get; } = new[]
    { new Choice<EntryFilter>(Models.EntryFilter.All, "Files and folders"), new(Models.EntryFilter.Files, "Files only"), new(Models.EntryFilter.Folders, "Folders only") };
    public RelayCommand SelectVisibleCommand { get; }
    public RelayCommand SelectAllCommand { get; }
    public RelayCommand ClearSelectionCommand { get; }
    public RelayCommand ClearFiltersCommand { get; }
    public RelayCommand ExpandAllCommand { get; }
    public RelayCommand CollapseAllCommand { get; }
    public RelayCommand<ResultItemViewModel> OpenCommand { get; }
    public RelayCommand<ResultItemViewModel> RevealCommand { get; }
    public RelayCommand<ResultItemViewModel> CopyPathCommand { get; }
    public RelayCommand<ResultItemViewModel> PropertiesCommand { get; }
    private bool operationsEnabled = true;
    public bool OperationsEnabled { get => operationsEnabled; set { if (SetProperty(ref operationsEnabled, value)) NotifyCopyCommands(); } }
    public AsyncRelayCommand CopyFilesCommand { get; }
    public RelayCommand CopyToFolderCommand { get; }
    public event Action? CopyToFolderRequested;
    public event Action<string>? ActionSucceeded;
    public IReadOnlyList<SearchResult> SelectedResults(bool visibleOnly = false) =>
        (visibleOnly ? VisibleResults : byPath.Values.AsEnumerable()).Where(x => x.IsSelected).Select(x => x.Result).ToArray();
    private void NotifyCopyCommands() { CopyFilesCommand.NotifyCanExecuteChanged(); CopyToFolderCommand.NotifyCanExecuteChanged(); }
    public event Action<string>? ActionFailed;
    public event Action? SelectionChanged;

    public ResultsViewModel(IResultActions actions, IFileClipboard? clipboard = null)
    {
        NameFilters.Changed+=ApplyFilters;ExtensionFilters.Changed+=ApplyFilters;
        RemoveHiddenSelectionCommand=new(()=>SetSelection(byPath.Values.Where(x=>!visiblePaths.Contains(x.AbsolutePath)),false));
        clipboard ??= new WindowsFileClipboard();
        CopyFilesCommand = new(async () =>
        {
            try
            {
                var paths = await clipboard.ValidateAsync(SelectedResults(HasFilters&&!IncludeHiddenClipboard).Select(x => x.AbsolutePath));
                clipboard.SetFiles(paths);
                ActionSucceeded?.Invoke($"{paths.Count:N0} item(s) copied to Windows clipboard. Paste in Explorer to copy; Explorer results are not FileForge transfers.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException or System.Runtime.InteropServices.ExternalException)
            { ActionFailed?.Invoke("Could not copy files to clipboard: " + ex.Message); }
        }, () => HasSelection && OperationsEnabled && FilterError.Length==0);
        CopyToFolderCommand = new(() => CopyToFolderRequested?.Invoke(), () => HasSelection && OperationsEnabled && FilterError.Length==0);
        SelectVisibleCommand = new(() => SetSelection(VisibleResults, true), () => VisibleResults.Count > 0);
        SelectAllCommand = new(() => SetSelection(byPath.Values, true), () => byPath.Count > 0);
        ClearSelectionCommand = new(() => SetSelection(byPath.Values, false), () => HasSelection);
        ClearFiltersCommand = new(ClearFilters, () => HasFilters);
        ExpandAllCommand = new(() => Expand(true), () => byTerm.Count > 0); CollapseAllCommand = new(() => Expand(false), () => byTerm.Count > 0);
        OpenCommand = new(x => Act(x, actions.Open), x => x is not null);
        RevealCommand = new(x => Act(x, actions.Reveal), x => x is not null);
        CopyPathCommand = new(x => Act(x, r => actions.CopyText(r.AbsolutePath)), x => x is not null);
        PropertiesCommand = new(x => Act(x, actions.ShowProperties), x => x is not null);
    }
    private void Act(ResultItemViewModel? item, Action<SearchResult> action)
    {
        if (item is null) return;
        try { action(item.Result); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException or ArgumentException or NotSupportedException)
        { ActionFailed?.Invoke("Windows action failed: " + ex.Message); }
    }
    public void Begin(SearchRequest request, bool useGrouped)
    {
        projecting = true;
        try
        {
            searchExcluded=0;executedOptions=request.Options;NameFilters.Clear();IncludedExtensions.ClearCommand.Execute(null);ExcludedExtensions.ClearCommand.Execute(null);IncludeHiddenClipboard=false;
            byPath.Clear(); byTerm.Clear(); outcomes.Clear(); FilterExtensions.Clear();
            selectionAnchor = null;
            filterName = filterTerm = ""; outcomeFilter = Models.OutcomeFilter.All; entryFilter = Models.EntryFilter.All;
            foreach (var input in TermInput.Prepare(request.Terms, request.Options).Where(x => x.Status == InputStatus.Valid))
                byTerm.Add(input.Value, new(input.Value, (group, value) => SetSelection(group.Items, value), RebuildRows));
            IsGrouped = useGrouped;
            OnPropertyChanged(nameof(FilterName)); OnPropertyChanged(nameof(FilterTerm));
            OnPropertyChanged(nameof(OutcomeFilter)); OnPropertyChanged(nameof(EntryFilter));
        }
        finally { projecting = false; }
        ApplyFilters(); NotifySelection();
    }
    public void AddBatch(IReadOnlyList<SearchResult> batch)
    {
        foreach (var result in batch)
        {
            if (byPath.ContainsKey(result.AbsolutePath)) continue;
            var item = new ResultItemViewModel(result);
            item.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(item.IsSelected) && !batchSelection) NotifySelection(); };
            byPath.Add(item.AbsolutePath, item);
            foreach (var term in result.MatchedTerms)
                if (byTerm.TryGetValue(term, out var group)) group.Items.Add(item);
        }
        UpdateExtensions(); ApplyFilters();
    }
    public void Complete(SearchReport report)
    {
        // Reconcile a result added by the engine just before cancellation interrupted delivery.
        searchExcluded=report.FilteredOutCount;AddBatch(report.Results);
        foreach (var outcome in report.Terms) outcomes[outcome.Term] = outcome;
        foreach (var invalid in report.Inputs.Where(x => x.Status == InputStatus.Invalid)) byTerm.Remove(invalid.Value);
        ApplyFilters();
    }
    private void UpdateExtensions()
    {
        var selected = FilterExtensions.Where(x => x.IsSelected).Select(x => x.Extension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var counts = byPath.Values.Where(x => x.Type == EntryType.File).GroupBy(x => x.Extension, StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase);
        var next = new List<ExtensionFilterViewModel>();
        projecting = true;
        foreach (var group in counts) next.Add(new(group.Key, group.Count(), () => { if (!projecting) ApplyFilters(); }) { IsSelected = selected.Contains(group.Key) });
        FilterExtensions.ReplaceWith(next);
        projecting = false;
    }
    public void ApplyFilters()
    {
        if (projecting) return;
        projecting = true;
        try
        {
            NameFilter filter;
            try { filter=new NameFilter(NameFilters.Apply(executedOptions with{Extensions=IncludedExtensions.GetExtensions(),ExcludedExtensions=ExcludedExtensions.GetExtensions(),NameContains=FilterName,NameExcludes=Array.Empty<string>(),ExcludePatterns=Array.Empty<string>(),ExcludeParentheses=false}) with{NameContains=NameFilters.NameContains});FilterError=""; }
            catch(ArgumentException ex){FilterError="Invalid filter: "+ex.Message;return;}
            var compact=string.IsNullOrWhiteSpace(FilterName)?null:new NameMatcher(FilterName,executedOptions with{Mode=MatchMode.Contains});
            var extensions = FilterExtensions.Where(x => x.IsSelected).Select(x => x.Extension).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var eligible = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in byTerm.Values)
            {
                var state = StateFor(group);
                if (!group.Term.Contains(FilterTerm, StringComparison.OrdinalIgnoreCase)) continue;
                if (OutcomeFilter switch
                {
                    Models.OutcomeFilter.Found => group.Items.Count == 0,
                    Models.OutcomeFilter.Missing => state != TermStatus.NotFound,
                    Models.OutcomeFilter.MultipleMatches => group.Items.Count < 2,
                    Models.OutcomeFilter.FilteredOut => state!=TermStatus.FilteredOut,
                    Models.OutcomeFilter.Unresolved => state != TermStatus.Unresolved,
                    _ => false
                }) continue;
                eligible.Add(group.Term);
            }
            var visible = byPath.Values.Where(x => filter.Allows(x.Name,x.Extension,x.Type) && (compact is null||compact.IsMatch(x.Name,x.Type))
                && (EntryFilter == Models.EntryFilter.All || (EntryFilter == Models.EntryFilter.Files) == (x.Type == EntryType.File))
                && (x.Type == EntryType.Directory || extensions.Count == 0 || extensions.Contains(x.Extension))
                && x.Result.MatchedTerms.Any(eligible.Contains)).ToArray();
            visiblePaths = visible.Select(x => x.AbsolutePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            VisibleResults.ReplaceWith(visible);
            foreach (var group in byTerm.Values) group.Update(StateFor(group), group.Items.Count,
                group.Items.Count(x => visiblePaths.Contains(x.AbsolutePath)));
            UnmatchedGroups.ReplaceWith(byTerm.Values.Where(x => eligible.Contains(x.Term) && x.Items.Count == 0));
            RebuildRowsCore(eligible);
            OnPropertyChanged(nameof(HasUnmatched)); OnPropertyChanged(nameof(ShowUnmatched)); OnPropertyChanged(nameof(HasRows)); OnPropertyChanged(nameof(VisibilitySummary));
            OnPropertyChanged(nameof(HasAdvancedFilters)); OnPropertyChanged(nameof(HasFilters)); OnPropertyChanged(nameof(AdvancedFilterSummary));
        }
        catch(System.Text.RegularExpressions.RegexMatchTimeoutException ex){FilterError="Filter timed out: "+ex.Message;}
        finally
        {
            projecting=false;OnPropertyChanged(nameof(HasFilters));OnPropertyChanged(nameof(HasAdvancedFilters));OnPropertyChanged(nameof(AdvancedFilterSummary));ClearFiltersCommand.NotifyCanExecuteChanged();
        }
        NotifySelection();
        SelectVisibleCommand.NotifyCanExecuteChanged(); SelectAllCommand.NotifyCanExecuteChanged();
        ClearFiltersCommand.NotifyCanExecuteChanged(); ExpandAllCommand.NotifyCanExecuteChanged(); CollapseAllCommand.NotifyCanExecuteChanged();
    }
    private TermStatus StateFor(ResultGroupViewModel group) => outcomes.TryGetValue(group.Term, out var outcome)
        ? outcome.Status : group.Items.Count > 1 ? TermStatus.MultipleMatches : group.Items.Count == 1 ? TermStatus.SingleMatch : TermStatus.Unresolved;
    private void RebuildRows() { if (!projecting) ApplyFilters(); }
    private void RebuildRowsCore(HashSet<string> eligible)
    {
        var rows = new List<object>();
        foreach (var group in byTerm.Values)
        {
            if (!eligible.Contains(group.Term)) continue;
            rows.Add(group);
            if (group.IsExpanded) rows.AddRange(group.Items.Where(x => visiblePaths.Contains(x.AbsolutePath)));
        }
        GroupedRows.ReplaceWith(rows);
    }
    private void Expand(bool value)
    {
        projecting = true;
        foreach (var group in byTerm.Values) group.IsExpanded = value;
        projecting = false;
        ApplyFilters();
    }
    private void ClearFilters()
    {
        projecting = true;
        NameFilters.Clear();IncludedExtensions.ClearCommand.Execute(null);ExcludedExtensions.ClearCommand.Execute(null);IncludeHiddenClipboard=false;
        FilterName = FilterTerm = ""; OutcomeFilter = Models.OutcomeFilter.All; EntryFilter = Models.EntryFilter.All;
        foreach (var extension in FilterExtensions) extension.IsSelected = false;
        projecting = false;
        ApplyFilters();
    }
    private void SetSelection(IEnumerable<ResultItemViewModel> items, bool value)
    {
        batchSelection = true;
        foreach (var item in items) item.IsSelected = value;
        batchSelection = false;
        NotifySelection();
    }
    public void SetRowSelection(IEnumerable<ResultItemViewModel> added, IEnumerable<ResultItemViewModel> removed)
    {
        if (IsProjecting) return;
        batchSelection = true;
        foreach (var item in removed) if (visiblePaths.Contains(item.AbsolutePath)) item.IsSelected = false;
        foreach (var item in added) item.IsSelected = true;
        batchSelection = false;
        NotifySelection();
    }
    public void SelectRow(ResultItemViewModel item, IReadOnlyList<ResultItemViewModel> orderedRows, bool control, bool shift, int? clickedIndex = null)
    {
        if (projecting) return;
        batchSelection = true;
        try
        {
            var end = clickedIndex ?? FindIndex(orderedRows, item.AbsolutePath);
            var start = selectionAnchor is null ? -1 : FindIndex(orderedRows, selectionAnchor);
            if (!control)
                foreach (var visible in VisibleResults) visible.IsSelected = false;
            if (shift && start >= 0 && end >= 0)
            {
                for (var i = Math.Min(start, end); i <= Math.Max(start, end); i++) orderedRows[i].IsSelected = true;
            }
            else
            {
                item.IsSelected = control ? !item.IsSelected : true;
                selectionAnchor = item.AbsolutePath;
            }
        }
        finally { batchSelection = false; }
        NotifySelection();
    }
    public void ToggleRow(ResultItemViewModel item)
    {
        selectionAnchor = item.AbsolutePath;
        item.IsSelected = !item.IsSelected;
    }
    private static int FindIndex(IReadOnlyList<ResultItemViewModel> rows, string path)
    {
        for (var i = 0; i < rows.Count; i++) if (StringComparer.OrdinalIgnoreCase.Equals(rows[i].AbsolutePath, path)) return i;
        return -1;
    }
    private void NotifySelection()
    {
        selectedFiles = selectedFolders = hiddenSelected = 0;
        foreach (var item in byPath.Values)
        {
            if (!item.IsSelected) continue;
            if (item.Type == EntryType.File) selectedFiles++; else selectedFolders++;
            if (!visiblePaths.Contains(item.AbsolutePath)) hiddenSelected++;
        }
        foreach (var group in byTerm.Values) group.NotifySelection();
        OnPropertyChanged(nameof(SelectedFiles)); OnPropertyChanged(nameof(SelectedFolders));
        OnPropertyChanged(nameof(HiddenSelected)); OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(HasSelection)); ClearSelectionCommand.NotifyCanExecuteChanged();
        NotifyCopyCommands(); SelectionChanged?.Invoke();
    }
}
