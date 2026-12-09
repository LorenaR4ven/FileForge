using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileForge.Core.Models;

namespace FileForge.Desktop.ViewModels;

public sealed class ResultGroupViewModel : ObservableObject
{
    private bool expanded = true;
    private int visibleCount;
    private TermStatus status = TermStatus.Unresolved;
    private readonly Action<ResultGroupViewModel, bool> select;
    private readonly Action changed;
    public string Term { get; }
    public List<ResultItemViewModel> Items { get; } = new();
    public int TotalCount { get; private set; }
    public TermStatus Status { get => status; private set => SetProperty(ref status, value); }
    public bool IsExpanded { get => expanded; set { if (SetProperty(ref expanded, value)) changed(); } }
    public bool CanSelect => Items.Count > 0;
    public bool? IsChecked
    {
        get => Items.Count == 0 || Items.All(x => !x.IsSelected) ? false : Items.All(x => x.IsSelected) ? true : null;
        set { if (CanSelect) select(this, value ?? IsChecked != true); }
    }
    public string Description => Status switch
    {
        TermStatus.FilteredOut => "Filtered out by search options",
        TermStatus.NotFound => "Not found",
        TermStatus.Unresolved when TotalCount == 0 => "Unresolved",
        _ => $"{TotalCount:N0} {(Items.All(x => x.Type == EntryType.File) ? (TotalCount == 1 ? "file" : "files") : Items.All(x => x.Type == EntryType.Directory) ? (TotalCount == 1 ? "folder" : "folders") : "items")}" +
            (visibleCount != TotalCount ? $" · {visibleCount:N0} visible" : "")
    };
    public RelayCommand ToggleCommand { get; }
    public ResultGroupViewModel(string term, Action<ResultGroupViewModel, bool> select, Action changed)
    {
        Term = term; this.select = select; this.changed = changed;
        ToggleCommand = new(() => IsExpanded = !IsExpanded);
    }
    public void Update(TermStatus state, int total, int visible)
    {
        Status = state; TotalCount = total; visibleCount = visible;
        OnPropertyChanged(nameof(Description)); OnPropertyChanged(nameof(CanSelect)); NotifySelection();
    }
    public void NotifySelection() => OnPropertyChanged(nameof(IsChecked));
}

public sealed class ExtensionFilterViewModel(string extension, int count, Action changed) : ObservableObject
{
    private bool selected;
    public string Extension { get; } = extension;
    public int Count { get; } = count;
    public string Label => $"{(string.IsNullOrEmpty(Extension) ? "(no extension)" : Extension)} ({Count:N0})";
    public bool IsSelected { get => selected; set { if (SetProperty(ref selected, value)) changed(); } }
}
