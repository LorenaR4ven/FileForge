using System.Diagnostics;
using System.Threading.Channels;
using FileForge.Core.Contracts;
using FileForge.Core.Models;

namespace FileForge.Desktop.Services;

/// <summary>Bounded backpressure on the engine worker; at most one UI delivery per 75 ms batch.</summary>
public sealed class BufferedSearchRunner(IFileSearchEngine engine, IUiDispatcher dispatcher)
{
    public async Task<SearchReport> RunAsync(SearchRequest request, Action<IReadOnlyList<SearchResult>> onBatch,
        Action<SearchProgress> onProgress, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var queue = Channel.CreateBounded<SearchResult>(new BoundedChannelOptions(2048)
        { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });
        var progress = new LatestProgress();
        var watch = Stopwatch.StartNew();
        var pump = PumpAsync();
        try
        {
            var report = await engine.SearchAsync(request, progress,
                result => queue.Writer.WriteAsync(result, linked.Token).AsTask().GetAwaiter().GetResult(), linked.Token).ConfigureAwait(false);
            queue.Writer.TryComplete();
            await pump.ConfigureAwait(false);
            return report;
        }
        catch
        {
            linked.Cancel();
            queue.Writer.TryComplete();
            try { await pump.ConfigureAwait(false); } catch { /* Preserve the original failure. */ }
            throw;
        }

        async Task PumpAsync()
        {
            try
            {
                do
                {
                    await Task.Delay(75).ConfigureAwait(false);
                    var batch = new List<SearchResult>(512);
                    while (batch.Count < 512 && queue.Reader.TryRead(out var result)) batch.Add(result);
                    var latest = progress.Value;
                    await dispatcher.InvokeAsync(() =>
                    {
                        if (batch.Count > 0) onBatch(batch);
                        onProgress(new(latest?.InspectedElements ?? 0, latest?.UniqueResults ?? 0,
                            latest?.Errors ?? 0, watch.Elapsed));
                    }).ConfigureAwait(false);
                } while (!queue.Reader.Completion.IsCompleted);
            }
            catch { linked.Cancel(); throw; }
        }
    }

    private sealed class LatestProgress : IProgress<SearchProgress>
    {
        private SearchProgress? value;
        public SearchProgress? Value => Volatile.Read(ref value);
        public void Report(SearchProgress item) => Interlocked.Exchange(ref value, item);
    }
}
