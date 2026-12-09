using FileForge.Core.Models;
using FileForge.Infrastructure.Search;

namespace FileForge.IntegrationTests;

public sealed class FailureTests
{
    private sealed class ObservedSource : IDirectorySource
    {
        private readonly DirectorySource real = new();
        public Dictionary<string, int> Visits { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? FailDirectory { get; init; }
        public bool FailDuringEnumeration { get; init; }
        public string? RemovedEntry { get; init; }
        public FileAttributes GetRootAttributes(string path) => real.GetRootAttributes(path);
        public IEnumerable<FileSystemInfo> Enumerate(string path)
        {
            Visits[path] = Visits.GetValueOrDefault(path) + 1;
            if (path == FailDirectory && !FailDuringEnumeration) throw new UnauthorizedAccessException("Synthetic denied access.");
            return Read(path);
        }
        private IEnumerable<FileSystemInfo> Read(string path)
        {
            foreach (var entry in real.Enumerate(path)) yield return entry;
            if (RemovedEntry is not null) yield return new FileInfo(RemovedEntry);
            if (path == FailDirectory && FailDuringEnumeration) throw new IOException("Synthetic disconnected directory.");
        }
    }

    [Fact]
    public async Task BulkVisitsEachDirectoryOnceRegardlessOfTermCount()
    {
        using var tree = new TemporaryTree();
        tree.File("a/b/044.png");
        tree.File("c/1294.png");
        var source = new ObservedSource();
        var terms = Enumerable.Range(0, 100).Select(x => (string?)x.ToString("D3")).ToArray();
        var report = await new FileSearchEngine(source).SearchAsync(new(tree.Root, terms, new()), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.Completed, report.Summary.Status);
        Assert.Equal(4, source.Visits.Count);
        Assert.All(source.Visits.Values, count => Assert.Equal(1, count));
        Assert.Equal(5, report.Summary.InspectedElements);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecoverableOpenAndMoveNextFailuresRetainResults(bool duringEnumeration)
    {
        using var tree = new TemporaryTree();
        tree.File("good.txt");
        var denied = tree.Folder("denied");
        var source = new ObservedSource { FailDirectory = denied, FailDuringEnumeration = duringEnumeration };
        var report = await new FileSearchEngine(source).SearchAsync(new(tree.Root, ["good", "missing"], new()), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(report.Results);
        Assert.Equal(SearchStatus.CompletedWithErrors, report.Summary.Status);
        Assert.Equal(1, report.Summary.UnresolvedTerms);
        Assert.Equal(0, report.Summary.NotFoundTerms);
        Assert.Equal(1, report.Summary.Errors);
        Assert.Equal(denied, Assert.Single(report.Errors).Path);
        Assert.Equal(duringEnumeration ? "EnumerationFailed" : "AccessDenied", report.Errors[0].Code);
    }

    [Fact]
    public async Task DisappearingEntryIsDiagnosedAndDoesNotAbortSearch()
    {
        using var tree = new TemporaryTree();
        tree.File("good.txt");
        var source = new ObservedSource { RemovedEntry = Path.Combine(tree.Root, "gone.txt") };
        var report = await new FileSearchEngine(source).SearchAsync(SearchRequest.Single(tree.Root, ".txt"), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(report.Results);
        Assert.Equal(SearchStatus.CompletedWithErrors, report.Summary.Status);
        Assert.Equal("MetadataFailed", Assert.Single(report.Errors).Code);
        Assert.Equal(2, report.Summary.InspectedElements);
    }

    [Fact]
    public async Task RegexTimeoutDisablesTermOnceAndContinuesOtherTerms()
    {
        using var tree = new TemporaryTree();
        for (var i = 0; i < 3; i++) tree.File(new string('a', 200) + $"!{i}.txt");
        var report = await new FileSearchEngine().SearchAsync(new(tree.Root, ["^(a+)+$", "!"], new()
        { Mode = MatchMode.Regex, RegexTimeout = TimeSpan.FromMilliseconds(1) }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.CompletedWithErrors, report.Summary.Status);
        Assert.Equal("RegexTimeout", Assert.Single(report.Errors).Code);
        Assert.Equal(3, report.Summary.UniqueFiles);
        Assert.Equal(1, report.Summary.UnresolvedTerms);
        Assert.Equal(1, report.Summary.FoundTerms);
    }

    [Fact]
    public async Task ObserverExceptionsAreNotMisreportedAsFilesystemErrors()
    {
        using var tree = new TemporaryTree();
        tree.File("x.txt");
        await Assert.ThrowsAsync<InvalidOperationException>(() => new FileSearchEngine().SearchAsync(
            SearchRequest.Single(tree.Root, "x"), onResult: _ => throw new InvalidOperationException("Observer failed."), cancellationToken: TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("../png")]
    [InlineData(".")]
    public async Task InvalidExtensionFiltersAreRejected(string extension)
    {
        using var tree = new TemporaryTree();
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "x", new() { Extensions = [extension] }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.InvalidRequest, report.Summary.Status);
        Assert.Equal("InvalidOptions", Assert.Single(report.Errors).Code);
    }
}
