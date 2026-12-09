using FileForge.Core.Models;
using FileForge.Infrastructure.Search;

namespace FileForge.IntegrationTests;

public sealed class LinkTests
{
    [Fact]
    public async Task WindowsJunctionLoopIsNotTraversed()
    {
        Assert.True(OperatingSystem.IsWindows(), "This validation requires Windows.");
        using var tree = new TemporaryTree();
        tree.File("item.txt");
        var link = Path.Combine(tree.Root, "junction");
        // mklink /J creates a junction without administrative privileges. Only synthetic paths are used.
        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            Arguments = $"/d /c mklink /J \"{link}\" \"{tree.Root}\""
        };
        using var process = System.Diagnostics.Process.Start(start)!;
        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var error = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode == 0, output + error);
        try
        {
            Assert.True(File.GetAttributes(link).HasFlag(FileAttributes.ReparsePoint));
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            cancellation.CancelAfter(TimeSpan.FromSeconds(5));
            var source = new CountedSource();
            var engine = new FileSearchEngine(source);
            var report = await engine.SearchAsync(SearchRequest.Single(tree.Root, "*", new()
            { Mode = MatchMode.Wildcard, ResultTypes = ResultTypes.Both }), cancellationToken: cancellation.Token);
            Assert.Equal(SearchStatus.CompletedWithErrors, report.Summary.Status);
            Assert.Contains(report.Errors,x=>x.Code=="Skipped");
            Assert.Equal(1, source.Enumerations);
            Assert.Equal(2, report.Summary.InspectedElements);
            Assert.Equal(1, report.Summary.UniqueDirectories);
            Assert.Equal(1, report.Summary.UniqueFiles);
            var invalid = await engine.SearchAsync(SearchRequest.Single(link, "*"), cancellationToken: cancellation.Token);
            Assert.Equal(SearchStatus.InvalidRequest, invalid.Summary.Status);
        }
        finally
        {
            Assert.Equal(tree.Root, Path.GetDirectoryName(Path.GetFullPath(link)));
            Directory.Delete(link);
        }
    }

    [Fact]
    public async Task DirectorySymlinkLoopIsReportedWithoutTraversalAndCannotBeRoot()
    {
        using var tree = new TemporaryTree();
        tree.File("item.txt");
        var link = Path.Combine(tree.Root, "loop");
        try { Directory.CreateSymbolicLink(link, tree.Root); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            Assert.Skip("Directory symlink creation unavailable without elevated privileges/developer mode: " + ex.Message);
        }
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            cancellation.CancelAfter(TimeSpan.FromSeconds(5));
            var source = new CountedSource();
            var engine = new FileSearchEngine(source);
            var report = await engine.SearchAsync(SearchRequest.Single(tree.Root, "*", new()
            { Mode = MatchMode.Wildcard, ResultTypes = ResultTypes.Both }), cancellationToken: cancellation.Token);
            Assert.Equal(SearchStatus.CompletedWithErrors, report.Summary.Status);
            Assert.Contains(report.Errors,x=>x.Code=="Skipped");
            Assert.Equal(1, report.Summary.UniqueFiles);
            Assert.Equal(1, report.Summary.UniqueDirectories);
            Assert.Equal(1, source.Enumerations);
            var directory = Assert.Single(report.UniqueDirectories);
            Assert.Equal("loop", directory.Name);
            Assert.Null(directory.Size);
            Assert.Null(directory.LastModifiedUtc);
            var invalid = await engine.SearchAsync(SearchRequest.Single(link, "*"), cancellationToken: cancellation.Token);
            Assert.Equal(SearchStatus.InvalidRequest, invalid.Summary.Status);
        }
        finally
        {
            Assert.Equal(tree.Root, Path.GetDirectoryName(Path.GetFullPath(link)));
            Directory.Delete(link); // Remove the link itself, never its target.
        }
    }

    private sealed class CountedSource : IDirectorySource
    {
        private readonly DirectorySource real = new();
        public int Enumerations { get; private set; }
        public FileAttributes GetRootAttributes(string path) => real.GetRootAttributes(path);
        public IEnumerable<FileSystemInfo> Enumerate(string path)
        {
            Enumerations++;
            return real.Enumerate(path);
        }
    }
}
