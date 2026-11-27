using FileForge.Core.Contracts;
using FileForge.Core.Models;
using FileForge.Core.Validation;
using FileForge.Desktop.Services;
using FileForge.Desktop.ViewModels;

namespace FileForge.Desktop.Tests;

internal sealed class ImmediateDispatcher : IUiDispatcher
{
    public Task InvokeAsync(Action action) { action(); return Task.CompletedTask; }
}
internal sealed class TestActions : IResultActions
{
    public string? LastAction { get; private set; }
    public bool Fail { get; set; }
    private void Record(string text) { if (Fail) throw new InvalidOperationException("Synthetic shell failure."); LastAction = text; }
    public void Open(SearchResult result) => Record("Open:" + result.AbsolutePath);
    public void Reveal(SearchResult result) => Record("Reveal:" + result.AbsolutePath);
    public void CopyText(string text) => Record(text);
    public void ShowProperties(SearchResult result) => Record("Properties:" + result.AbsolutePath);
}
internal sealed class AcceptSource : ISourceValidator
{
    public Task<string?> ValidateAsync(string path, CancellationToken cancellationToken) => Task.FromResult<string?>(null);
}
internal sealed class StubEngine : IFileSearchEngine
{
    public int Calls { get; private set; }
    public Func<SearchRequest, IProgress<SearchProgress>?, Action<SearchResult>?, CancellationToken, Task<SearchReport>> Run { get; init; } =
        (request, _, _, _) => Task.FromResult(Data.Report(request, Array.Empty<SearchResult>()));
    public Task<SearchReport> SearchAsync(SearchRequest request, IProgress<SearchProgress>? progress = null,
        Action<SearchResult>? onResult = null, CancellationToken cancellationToken = default)
    { Calls++; return Run(request, progress, onResult, cancellationToken); }
}
internal static class Data
{
    public const string Root = @"C:\FileForgeSynthetic";
    public static SearchResult File(string name, params string[] terms) => new(name, Path.Combine(Root, name), name,
        Path.GetExtension(name), EntryType.File, 100, DateTimeOffset.Parse("2026-01-01T00:00:00Z"), Array.AsReadOnly(terms));
    public static SearchReport Report(SearchRequest request, IReadOnlyList<SearchResult> results, SearchStatus status = SearchStatus.Completed,
        params SearchError[] errors)
    {
        var inputs = TermInput.Prepare(request.Terms, request.Options);
        var terms = inputs.Where(x => x.Status == InputStatus.Valid).Select(x =>
        {
            var count = results.Count(r => r.MatchedTerms.Contains(x.Value));
            return new TermOutcome(x.Value, count, count > 1 ? TermStatus.MultipleMatches : count == 1 ? TermStatus.SingleMatch
                : status == SearchStatus.Completed ? TermStatus.NotFound : TermStatus.Unresolved);
        }).ToArray();
        return new(new(inputs.Count, terms.Length, inputs.Count(x => x.Status == InputStatus.Duplicate),
            inputs.Count(x => x.Status == InputStatus.Empty), 0, terms.Count(x => x.MatchCount > 0),
            terms.Count(x => x.Status == TermStatus.NotFound), terms.Count(x => x.Status == TermStatus.Unresolved), terms.Count(x => x.MatchCount > 1),
            results.Count(x => x.Type == EntryType.File), results.Count(x => x.Type == EntryType.Directory), results.Count,
            errors.Length, TimeSpan.FromMilliseconds(42), status), inputs, terms, results, errors);
    }
    public static MainViewModel CreateMain(StubEngine engine)
    {
        var main = new MainViewModel(engine, new ImmediateDispatcher(), new AcceptSource(), new TestActions());
        main.Configuration.SourcePath = Root; main.Configuration.SingleText = "044";
        return main;
    }
}
