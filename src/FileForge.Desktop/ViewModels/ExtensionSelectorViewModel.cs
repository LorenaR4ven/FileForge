using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileForge.Core.Models;
using FileForge.Core.Validation;
using FileForge.Desktop.Models;

namespace FileForge.Desktop.ViewModels;

public sealed class ExtensionOptionViewModel : ObservableObject
{
    private bool isSelected;
    public string Extension { get; }
    public string Label => "." + Extension;
    public RelayCommand RemoveCommand { get; }
    public bool IsSelected { get => isSelected; set => SetProperty(ref isSelected, value); }
    public ExtensionOptionViewModel(string extension)
    {
        Extension = extension;
        RemoveCommand = new(() => IsSelected = false);
    }
}

public sealed class ExtensionCategoryViewModel : ObservableObject
{
    private readonly Action<ExtensionCategoryViewModel, bool> select;
    public string Name { get; }
    public string SelectionCount => $"{Options.Count(x => x.IsSelected)}/{Options.Count}";
    public BatchCollection<ExtensionOptionViewModel> Options { get; } = new();
    public bool? IsChecked
    {
        get => Options.Count == 0 || Options.All(x => !x.IsSelected) ? false
            : Options.All(x => x.IsSelected) ? true : null;
        set => select(this, value ?? IsChecked != true);
    }
    public ExtensionCategoryViewModel(string name, Action<ExtensionCategoryViewModel, bool> select)
    { Name = name; this.select = select; }
    public void NotifySelection() { OnPropertyChanged(nameof(IsChecked)); OnPropertyChanged(nameof(SelectionCount)); }
}

public sealed class ExtensionSelectorViewModel : ObservableObject
{
    private readonly Dictionary<string, ExtensionOptionViewModel> options = new(StringComparer.OrdinalIgnoreCase);
    private bool updating;
    private string customText = "";
    private string error = "";
    public BatchCollection<ExtensionCategoryViewModel> Categories { get; } = new();
    public BatchCollection<ExtensionOptionViewModel> Selected { get; } = new();
    public string CustomText { get => customText; set => SetProperty(ref customText, value); }
    public string Error { get => error; private set => SetProperty(ref error, value); }
    public string Summary => Selected.Count == 0 ? "All file extensions" : $"{Selected.Count} selected";
    public bool HasSelection => Selected.Count > 0;
    public RelayCommand AddCustomCommand { get; }
    public RelayCommand ClearCommand { get; }
    public event Action? Changed;

    public ExtensionSelectorViewModel()
    {
        var definitions = new (string Name, string Values)[]
        {
            ("Images", "png jpg jpeg webp tiff tif bmp gif"), ("Design", "ai psd indd idml cdr svg eps"),
            ("Documents", "pdf docx doc txt md rtf"), ("Spreadsheets", "xlsx xls csv ods"),
            ("Archives", "zip rar 7z tar gz"), ("Videos", "mp4 mov avi mkv webm"),
            ("Audio", "mp3 wav flac ogg m4a"), ("Presentations", "pptx ppt odp"),
            ("Development", "js ts json xml html css cs py"), ("Other", "")
        };
        foreach (var (name, values) in definitions)
        {
            var category = new ExtensionCategoryViewModel(name, SelectCategory);
            foreach (var value in values.Split(' ', StringSplitOptions.RemoveEmptyEntries)) AddOption(category, value);
            Categories.Add(category);
        }
        AddCustomCommand = new(AddCustom);
        ClearCommand = new(() =>
        {
            updating = true;
            foreach (var option in options.Values) option.IsSelected = false;
            updating = false;
            Refresh();
        });
    }

    public string[] GetExtensions() => Selected.Select(x => x.Extension).ToArray();
    private ExtensionOptionViewModel AddOption(ExtensionCategoryViewModel category, string value)
    {
        var option = new ExtensionOptionViewModel(value);
        option.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(option.IsSelected) && !updating) Refresh(); };
        options.Add(value, option);
        category.Options.Add(option);
        return option;
    }
    private void SelectCategory(ExtensionCategoryViewModel category, bool selected)
    {
        updating = true;
        foreach (var option in category.Options) option.IsSelected = selected;
        updating = false;
        Refresh();
    }
    private void AddCustom()
    {
        var terms = CustomText.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim().TrimStart('.').ToLowerInvariant()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var validation = TermInput.ValidateOptions(new SearchOptions { Extensions = terms });
        if (terms.Length == 0 || validation is not null)
        { Error = validation ?? "Enter at least one extension."; return; }
        updating = true;
        foreach (var term in terms)
        {
            if (!options.TryGetValue(term, out var option)) option = AddOption(Categories[^1], term);
            option.IsSelected = true;
        }
        updating = false;
        CustomText = "";
        Error = "";
        Refresh();
    }
    private void Refresh()
    {
        Selected.ReplaceWith(options.Values.Where(x => x.IsSelected));
        foreach (var category in Categories) category.NotifySelection();
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HasSelection));
        Changed?.Invoke();
    }
}
