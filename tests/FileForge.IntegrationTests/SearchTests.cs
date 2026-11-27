using FileForge.Core.Models;
using FileForge.Infrastructure.Search;

namespace FileForge.IntegrationTests;

public sealed class SearchTests
{
    [Fact]
    public async Task BulkReportSeparatesTermsFilesAndDirectories()
    {
        using var tree = new TemporaryTree();
        tree.File("044 - Produto.png");
        tree.File("sub/044 - Produto.png");
        tree.File("sub/1294 A - Remendo.ai");
        tree.Folder("044 folder");
        var report = await new FileSearchEngine().SearchAsync(new(tree.Root,
            ["044", "Produto", "missing", "044", "  "], new() { ResultTypes = ResultTypes.Both }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.Completed, report.Summary.Status);
        Assert.Equal(5, report.Summary.ReceivedTerms);
        Assert.Equal(3, report.Summary.UniqueValidTerms);
        Assert.Equal(1, report.Summary.DuplicateEntries);
        Assert.Equal(1, report.Summary.EmptyEntries);
        Assert.Equal(2, report.Summary.FoundTerms);
        Assert.Equal(1, report.Summary.NotFoundTerms);
        Assert.Equal(2, report.Summary.MultipleMatchTerms);
        Assert.Equal(2, report.Summary.UniqueFiles);
        Assert.Equal(1, report.Summary.UniqueDirectories);
        Assert.Equal(5, report.Summary.InspectedElements);
        Assert.All(report.UniqueFiles, x => Assert.Equal(2, x.MatchedTerms.Count));
        Assert.Equal(3, report.Results.Select(x => x.AbsolutePath).Distinct().Count());
        Assert.Equal(2, report.UniqueFiles.Count());
        Assert.All(report.Results, x => Assert.Equal(x.AbsolutePath, Path.Combine(tree.Root, x.RelativePath)));
        Assert.All(report.UniqueFiles, x => { Assert.Equal(9, x.Size); Assert.NotNull(x.LastModifiedUtc); });
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public async Task RecursionIsOptional(bool recursive, int expected)
    {
        using var tree = new TemporaryTree();
        tree.File("x.png");
        tree.File("sub/x.png");
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "x", new() { Recursive = recursive }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(expected, report.Summary.UniqueFiles);
    }

    [Theory]
    [InlineData(ResultTypes.Files, 1, 0)]
    [InlineData(ResultTypes.Directories, 0, 1)]
    [InlineData(ResultTypes.Both, 1, 1)]
    public async Task TypeAndMultipleExtensionsFilterResults(ResultTypes types, int files, int directories)
    {
        using var tree = new TemporaryTree();
        tree.File("item.PNG");
        tree.File("other.ai");
        tree.File("item.txt");
        tree.Folder("item.dir");
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "item", new()
        { ResultTypes = types, Extensions = ["png", ".AI"] }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(files, report.Summary.UniqueFiles);
        Assert.Equal(directories, report.Summary.UniqueDirectories);
        var all = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "*", new()
        { Mode = MatchMode.Wildcard, Extensions = ["png", "ai"] }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(2, all.Summary.UniqueFiles);
    }

    [Theory]
    [InlineData(MatchMode.Contains, "044")]
    [InlineData(MatchMode.Exact, "044 - Ação")]
    [InlineData(MatchMode.StartsWith, "044")]
    [InlineData(MatchMode.EndsWith, ".png")]
    [InlineData(MatchMode.ProductCode, "044")]
    [InlineData(MatchMode.Wildcard, "044*.png")]
    [InlineData(MatchMode.Regex, @"^044.*\.png$")]
    public async Task AllModesWorkThroughEngine(MatchMode mode, string term)
    {
        using var tree = new TemporaryTree();
        tree.File("044 - Ação.png");
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, term, new() { Mode = mode }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(report.Results);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad\0path")]
    public async Task InvalidPathsReturnDiagnosticReports(string path)
    {
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(path, "x"), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.InvalidRequest, report.Summary.Status);
        Assert.Equal(0, report.Summary.NotFoundTerms);
        Assert.Equal(1, report.Summary.UnresolvedTerms);
        Assert.Single(report.Errors);
    }

    [Fact]
    public async Task MissingAndFileSourcesAreRejected()
    {
        using var tree = new TemporaryTree();
        foreach (var path in new[] { Path.Combine(tree.Root, "absent"), tree.File("file.txt") })
        {
            var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(path, "x"), cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(SearchStatus.InvalidRequest, report.Summary.Status);
            Assert.Equal(0, report.Summary.InspectedElements);
        }
    }

    [Fact]
    public async Task InvalidRegexRejectsOperationBeforeScanning()
    {
        using var tree = new TemporaryTree();
        tree.File("x.txt");
        var report = await new FileSearchEngine().SearchAsync(new(tree.Root, ["x", "["], new() { Mode = MatchMode.Regex }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.InvalidRequest, report.Summary.Status);
        Assert.Equal(1, report.Summary.InvalidEntries);
        Assert.Equal(1, report.Summary.UniqueValidTerms);
        Assert.Equal(0, report.Summary.InspectedElements);
        Assert.Equal("InvalidPattern", Assert.Single(report.Errors).Code);
    }

    [Fact]
    public async Task PreCancellationReturnsReport()
    {
        using var tree = new TemporaryTree();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "x"), cancellationToken: cancellation.Token);
        Assert.Equal(SearchStatus.Cancelled, report.Summary.Status);
        Assert.Equal(1, report.Summary.UnresolvedTerms);
    }

    [Fact]
    public async Task ProgressiveResultsAllowCancellationAndPreservePartialCounts()
    {
        using var tree = new TemporaryTree();
        for (var i = 0; i < 20; i++) tree.File($"item{i}.txt");
        using var cancellation = new CancellationTokenSource();
        var delivered = new List<SearchResult>();
        var progress = new List<SearchProgress>();
        var report = await new FileSearchEngine().SearchAsync(new(tree.Root, ["item", "missing"], new()),
            new InlineProgress<SearchProgress>(progress.Add), x => { delivered.Add(x); cancellation.Cancel(); }, cancellation.Token);
        Assert.Single(delivered);
        Assert.Single(report.Results);
        Assert.Equal(SearchStatus.Cancelled, report.Summary.Status);
        Assert.Equal(1, report.Summary.FoundTerms);
        Assert.Equal(1, report.Summary.UnresolvedTerms);
        Assert.Equal(0, report.Summary.NotFoundTerms);
        Assert.Equal(report.Summary.InspectedElements, progress[^1].InspectedElements);
    }

    [Fact]
    public async Task ProgressIsThrottledAndHasFinalSnapshot()
    {
        using var tree = new TemporaryTree();
        for (var i = 0; i < 100; i++) tree.File($"x{i}.txt");
        var updates = new List<SearchProgress>();
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "x",
            new() { ProgressInterval = TimeSpan.FromDays(1) }), new InlineProgress<SearchProgress>(updates.Add), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(2, updates.Count);
        Assert.Equal(100, updates[^1].UniqueResults);
        Assert.Equal(report.Summary.Duration, updates[^1].Elapsed);
    }

    [Fact]
    public async Task WindowsHiddenFilesAndSubtreesAreOptional()
    {
        Assert.True(OperatingSystem.IsWindows(), "This validation requires Windows.");
        using var tree = new TemporaryTree();
        var file = tree.File("hidden.txt");
        var folder = tree.Folder("secret");
        tree.File("secret/nested.txt");
        File.SetAttributes(file, File.GetAttributes(file) | FileAttributes.Hidden);
        File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.Hidden);
        var hidden = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "*", new() { Mode = MatchMode.Wildcard }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Empty(hidden.Results);
        Assert.Equal(2, hidden.Summary.InspectedElements);
        var included = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "*", new()
        { Mode = MatchMode.Wildcard, IncludeHidden = true, ResultTypes = ResultTypes.Both }), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(2, included.Summary.UniqueFiles);
        Assert.Equal(1, included.Summary.UniqueDirectories);
    }

    [Fact]
    public async Task SearchDoesNotReadLockedFileContentsOrModifyFiles()
    {
        using var tree = new TemporaryTree();
        var path = tree.File("locked.txt", "synthetic content");
        var before = File.GetLastWriteTimeUtc(path);
        using (var handle = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var report = await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root, "locked"), cancellationToken: TestContext.Current.CancellationToken);
            Assert.Single(report.Results);
            Assert.Empty(report.Errors);
        }
        Assert.Equal("synthetic content", File.ReadAllText(path));
        Assert.Equal(before, File.GetLastWriteTimeUtc(path));
    }

    [Fact]
    public async Task EmptyAndDuplicateTermsHaveConsistentCounts()
    {
        using var tree = new TemporaryTree();
        tree.File("044.png");
        var report = await new FileSearchEngine().SearchAsync(SearchRequest.Bulk(tree.Root, "044\t 044 \n\n"), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(4, report.Summary.ReceivedTerms);
        Assert.Equal(1, report.Summary.DuplicateEntries);
        Assert.Equal(2, report.Summary.EmptyEntries);
        Assert.Equal(1, report.Summary.UniqueValidTerms);
        Assert.Equal(1, report.Summary.FoundTerms);
        var empty = await new FileSearchEngine().SearchAsync(SearchRequest.Bulk(tree.Root, "\t\n"), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.InvalidRequest, empty.Summary.Status);
    }
}
