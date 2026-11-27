using FileForge.Core.Models;

namespace FileForge.Core.Contracts;

public interface IFileSearchEngine
{
    /// <summary>Runs on a worker thread. onResult runs synchronously there; observer exceptions propagate.</summary>
    Task<SearchReport> SearchAsync(SearchRequest request, IProgress<SearchProgress>? progress = null,
        Action<SearchResult>? onResult = null, CancellationToken cancellationToken = default);
}
