using FileForge.Core.Models;

namespace FileForge.Desktop.Services;

public interface IResultActions
{
    void Open(SearchResult result);
    void Reveal(SearchResult result);
    void CopyText(string text);
    void ShowProperties(SearchResult result);
}
