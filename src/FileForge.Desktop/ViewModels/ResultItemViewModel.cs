using CommunityToolkit.Mvvm.ComponentModel;
using FileForge.Core.Models;
using FileForge.Desktop.Models;

namespace FileForge.Desktop.ViewModels;

public sealed class ResultItemViewModel(SearchResult result) : ObservableObject
{
    private bool isSelected;
    public SearchResult Result { get; } = result;
    public string Name => Result.Name;
    public string AbsolutePath => Result.AbsolutePath;
    public string Location => string.IsNullOrEmpty(Path.GetDirectoryName(Result.RelativePath)) || Path.GetDirectoryName(Result.RelativePath) == "."
        ? "Root" : Path.GetDirectoryName(Result.RelativePath)!;
    public FileIconKind IconKind => FileIconCatalog.Classify(Extension, Type);
    public string Extension => Result.Extension;
    public EntryType Type => Result.Type;
    public string TypeText => Type == EntryType.Directory ? "Folder" : string.IsNullOrEmpty(Extension) ? "File" : Extension.TrimStart('.').ToUpperInvariant() + " file";
    public long? Size => Result.Size;
    public string SizeText => Size is null ? "—" : Size < 1024 ? $"{Size:N0} B" : Size < 1048576 ? $"{Size / 1024d:N1} KB" : $"{Size / 1048576d:N1} MB";
    public DateTimeOffset? Modified => Result.LastModifiedUtc;
    public string ModifiedText => Modified?.LocalDateTime.ToString("yyyy-MM-dd HH:mm") ?? "—";
    public string MatchedTerms => string.Join(", ", Result.MatchedTerms);
    public bool IsSelected { get => isSelected; set => SetProperty(ref isSelected, value); }
}
