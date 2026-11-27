using FileForge.Core.Models;
using FileForge.Desktop.Models;
using FileForge.Desktop.Services;

namespace FileForge.Desktop.Tests;
public sealed class MainViewModelTests
{
    [Theory]
    [InlineData(SearchStatus.Completed, true, OperationState.Completed)]
    [InlineData(SearchStatus.Completed, false, OperationState.NoResults)]
    [InlineData(SearchStatus.Cancelled, true, OperationState.Cancelled)]
    [InlineData(SearchStatus.CompletedWithErrors, true, OperationState.CompletedWithWarnings)]
    [InlineData(SearchStatus.InvalidRequest, false, OperationState.Failed)]
    public async Task FinalStatesUseEngineReports(SearchStatus status, bool hasResults, OperationState state)
    {
        var engine = new StubEngine
        {
            Run = (request, progress, onResult, _) => Task.Run(() =>
            {
                var results = hasResults ? new[] { Data.File("044.png", "044") } : Array.Empty<SearchResult>();
                foreach (var result in results) onResult?.Invoke(result);
                progress?.Report(new(123, results.Length, status == SearchStatus.CompletedWithErrors ? 1 : 0, TimeSpan.FromSeconds(1)));
                return Data.Report(request, results, status, status == SearchStatus.CompletedWithErrors
                    ? [new(Data.Root, "EnumerationFailed", "Synthetic IO failure")] : Array.Empty<SearchError>());
            }, CancellationToken.None)
        };
        var main = Data.CreateMain(engine);
        await main.SearchAsync();
        Assert.Equal(state, main.State); Assert.False(main.IsBusy);
        Assert.Equal(hasResults ? 1 : 0, main.UniqueFiles);
        Assert.Equal(main.Report!.Summary.Duration, main.Elapsed);
        if (status == SearchStatus.CompletedWithErrors) { Assert.Single(main.Errors); Assert.True(main.HasErrors); }
    }
    [Fact]
    public async Task InvalidParametersDoNotInvokeEngine()
    {
        var engine = new StubEngine(); var main = Data.CreateMain(engine); main.Configuration.SingleText = " ";
        await main.SearchAsync();
        Assert.Equal(0, engine.Calls); Assert.Equal(OperationState.Failed, main.State); Assert.NotEmpty(main.Message);
    }
    [Fact]
    public async Task CancellationRemainsCancellingUntilEngineAcknowledgesAndPreservesPartialResults()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var acknowledge = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var engine = new StubEngine
        {
            Run = async (request, _, onResult, token) =>
            {
                var result = Data.File("044.png", "044"); onResult?.Invoke(result); started.SetResult();
                await acknowledge.Task.WaitAsync(TestContext.Current.CancellationToken);
                Assert.True(token.IsCancellationRequested);
                return Data.Report(request, [result], SearchStatus.Cancelled);
            }
        };
        var main = Data.CreateMain(engine); main.Configuration.ModeIndex = 1; main.Configuration.BulkText = "044\nmissing";
        var search = main.SearchAsync();
        await started.Task.WaitAsync(TestContext.Current.CancellationToken);
        main.CancelCommand.Execute(null);
        Assert.Equal(OperationState.Cancelling, main.State); Assert.True(main.IsBusy);
        Assert.False(main.SearchCommand.CanExecute(null));
        acknowledge.SetResult(); await search;
        Assert.Equal(OperationState.Cancelled, main.State); Assert.Single(main.Results.AllResults);
        Assert.Equal(1, main.UnresolvedTerms); Assert.Equal(0, main.MissingTerms);
    }
    [Fact]
    public async Task ConcurrentSearchesArePreventedAndProgressIsDeliveredBeforeCompletion()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var engine = new StubEngine
        {
            Run = async (request, progress, onResult, _) =>
            {
                onResult?.Invoke(Data.File("044.png", "044")); progress?.Report(new(555, 1, 0, TimeSpan.FromSeconds(1)));
                started.SetResult(); await release.Task.WaitAsync(TestContext.Current.CancellationToken);
                return Data.Report(request, [Data.File("044.png", "044")]);
            }
        };
        var main = Data.CreateMain(engine); var search = main.SearchAsync();
        await started.Task.WaitAsync(TestContext.Current.CancellationToken);
        await main.SearchAsync(); Assert.Equal(1, engine.Calls);
        // Wait for a real buffered UI delivery, not an arbitrary fixed timer assertion.
        var delivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        main.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(main.Inspected) && main.Inspected == 555) delivered.TrySetResult(); };
        if (main.Inspected != 555) await delivered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Single(main.Results.AllResults);
        Assert.Equal(OperationState.Searching, main.State);
        release.SetResult(); await search;
    }
    [Fact]
    public async Task ExecutedConfigurationRemainsAssociatedWithOldResults()
    {
        var main = Data.CreateMain(new StubEngine()); await main.SearchAsync();
        var executed = main.ExecutedRequest;
        main.Configuration.SingleText = "changed";
        Assert.True(main.ConfigurationChanged); Assert.Equal("044", executed!.Terms.Single());
        Assert.Same(executed, main.ExecutedRequest);
    }
    [Fact]
    public async Task TotalsRemainUnchangedByVisualFilters()
    {
        var main = Data.CreateMain(new StubEngine { Run = (request, _, _, _) => Task.FromResult(Data.Report(request, [Data.File("044.png", "044")])) });
        await main.SearchAsync(); main.Results.FilterName = "does not exist";
        Assert.Empty(main.Results.VisibleResults); Assert.Equal(1, main.UniqueFiles); Assert.Equal(1, main.FoundTerms);
    }
    [Fact]
    public async Task EngineFailureIsReportedWithoutCrashing()
    {
        var main = Data.CreateMain(new StubEngine { Run = (_, _, _, _) => throw new IOException("Synthetic fatal failure") });
        await main.SearchAsync();
        Assert.Equal(OperationState.Failed, main.State); Assert.Contains("Synthetic fatal failure", main.Message);
        Assert.Single(main.Errors); Assert.True(main.IsIdle);
        Assert.Equal(1, main.UnresolvedTerms); Assert.Equal(0, main.MissingTerms);
    }
    [Fact]
    public async Task RunnerBoundsDeliveryAndRecoversUndeliveredFinalResult()
    {
        var engine = new StubEngine
        {
            Run = (request, _, deliver, _) => Task.Run(() =>
            {
                var results = Enumerable.Range(0, 3000).Select(i => Data.File($"044-{i}.png", "044")).ToArray();
                foreach (var result in results.Take(2999)) deliver?.Invoke(result);
                return Data.Report(request, results, SearchStatus.Cancelled);
            }, CancellationToken.None)
        };
        var main = Data.CreateMain(engine); await main.SearchAsync();
        Assert.Equal(3000, main.Results.AllResults.Count); Assert.Equal(OperationState.Cancelled, main.State);
    }
    [Fact]
    public async Task RealEngineIntegratesWithPresentationUsingOnlySyntheticFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), "FileForge-desktop-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "044 - Product.png"), "synthetic");
            var main = new ViewModels.MainViewModel(new Infrastructure.Search.FileSearchEngine(), new ImmediateDispatcher(), new SourceValidator(), new TestActions());
            main.Configuration.SourcePath = root; main.Configuration.ModeIndex = 1; main.Configuration.BulkText = "044\nmissing";
            await main.SearchAsync();
            Assert.Equal(OperationState.Completed, main.State); Assert.Equal(1, main.FoundTerms); Assert.Equal(1, main.MissingTerms);
            Assert.Single(main.Results.AllResults);
        }
        finally
        {
            Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())), Path.GetDirectoryName(Path.GetFullPath(root)));
            Assert.StartsWith("FileForge-desktop-test-", Path.GetFileName(root));
            Directory.Delete(root, true);
        }
    }
}
