using FileForge.Core.Models;
using FileForge.Desktop.Models;
using FileForge.Desktop.ViewModels;

namespace FileForge.Desktop.Tests;
public sealed class ResultsTests
{
    private static ResultsViewModel Create()
    {
        var results = new ResultsViewModel(new TestActions());
        var request = new SearchRequest(Data.Root, ["044", "Product", "missing"], new());
        results.Begin(request, true);
        results.Complete(Data.Report(request, [Data.File("044 - Product.png", "044", "Product"), Data.File("044.ai", "044")]));
        return results;
    }
    [Fact]
    public void SharedFilesHaveOneSelectionIdentityAcrossGroupsAndViews()
    {
        var results = Create();
        var groups = results.Groups.ToArray();
        Assert.Equal(new[] { "044", "Product", "missing" }, groups.Select(x => x.Term));
        Assert.Same(groups[0].Items[0], groups[1].Items[0]);
        groups[1].IsChecked = true;
        Assert.Equal(1, results.SelectedFiles); Assert.Null(groups[0].IsChecked);
        results.IsGrouped = false;
        Assert.Equal(1, results.SelectedFiles); Assert.Equal(2, results.VisibleResults.Count);
        results.IsGrouped = true;
        Assert.Equal(1, results.SelectedFiles);
        groups[1].IsChecked = null;
        Assert.Equal(0, results.SelectedFiles);
    }
    [Fact]
    public void FiltersPreserveSelectionAndDoNotReclassifyHiddenMatchesAsMissing()
    {
        var results = Create();
        results.SelectAllCommand.Execute(null);
        results.FilterName = "absent";
        Assert.Empty(results.VisibleResults); Assert.Equal(2, results.HiddenSelected);
        Assert.Equal(TermStatus.MultipleMatches, results.Groups.First().Status);
        Assert.Contains("0 visible", results.Groups.First().Description);
        Assert.Equal("missing", Assert.Single(results.UnmatchedGroups).Term);
        results.ClearFiltersCommand.Execute(null);
        Assert.Equal(2, results.SelectedFiles); Assert.Equal(0, results.HiddenSelected);
    }
    [Fact]
    public void SelectionCommandsDistinguishVisibleAndGlobal()
    {
        var results = Create();
        results.FilterName = "Product";
        results.SelectVisibleCommand.Execute(null); Assert.Equal(1, results.SelectedFiles);
        results.SelectAllCommand.Execute(null); Assert.Equal(2, results.SelectedFiles); Assert.Equal(1, results.HiddenSelected);
        results.ClearSelectionCommand.Execute(null); Assert.Equal(0, results.SelectedFiles);
    }
    [Fact]
    public void ExtensionAndTermFiltersSupportMultipleSelections()
    {
        var results = Create();
        Assert.Equal(2, results.FilterExtensions.Count);
        results.FilterExtensions.First(x => x.Extension == ".png").IsSelected = true;
        Assert.Single(results.VisibleResults);
        results.FilterExtensions.First(x => x.Extension == ".ai").IsSelected = true;
        Assert.Equal(2, results.VisibleResults.Count);
        results.FilterTerm = "Product";
        Assert.Single(results.VisibleResults); Assert.Single(results.GroupedRows.OfType<ResultGroupViewModel>());
    }
    [Theory]
    [InlineData(OutcomeFilter.Found, 2)]
    [InlineData(OutcomeFilter.Missing, 0)]
    [InlineData(OutcomeFilter.MultipleMatches, 2)]
    [InlineData(OutcomeFilter.Unresolved, 0)]
    public void OutcomeFiltersUseTermOutcomes(OutcomeFilter filter, int count)
    {
        var results = Create(); results.OutcomeFilter = filter;
        Assert.Equal(count, results.VisibleResults.Count);
        if (filter == OutcomeFilter.Missing) Assert.Equal("missing", Assert.Single(results.UnmatchedGroups).Term);
    }
    [Fact]
    public void CancelledReportKeepsUnresolvedGroupsAndPartialResults()
    {
        var results = new ResultsViewModel(new TestActions());
        var request = new SearchRequest(Data.Root, ["044", "missing"], new());
        results.Begin(request, true);
        results.Complete(Data.Report(request, [Data.File("044.png", "044")], SearchStatus.Cancelled));
        Assert.Single(results.VisibleResults); Assert.Equal(TermStatus.Unresolved, Assert.Single(results.UnmatchedGroups).Status);
        Assert.False(results.UnmatchedGroups[0].CanSelect);
    }
    [Fact]
    public void CollapseAndExpandDoNotLoseSelectionOrData()
    {
        var results = Create(); results.SelectAllCommand.Execute(null);
        results.CollapseAllCommand.Execute(null);
        Assert.Equal(3, results.GroupedRows.Count); Assert.Equal(2, results.SelectedFiles);
        results.ExpandAllCommand.Execute(null);
        Assert.Equal(6, results.GroupedRows.Count); Assert.Equal(2, results.VisibleResults.Count);
    }
    [Fact]
    public void NewSearchClearsSelectionAndFilters()
    {
        var results = Create(); results.SelectAllCommand.Execute(null); results.FilterName = "Product";
        results.Begin(SearchRequest.Single(Data.Root, "new"), false);
        Assert.Equal(0, results.SelectedFiles); Assert.Empty(results.VisibleResults); Assert.Empty(results.FilterName);
    }
    [Fact]
    public void WindowsActionsOnlyRunOnExplicitCommandsAndFailuresAreReported()
    {
        var actions = new TestActions();
        var results = new ResultsViewModel(actions);
        var request = SearchRequest.Single(Data.Root, "044");
        results.Begin(request, false); results.AddBatch([Data.File("044.png", "044")]);
        Assert.Null(actions.LastAction);
        results.CopyPathCommand.Execute(results.AllResults.Single());
        Assert.Equal(results.AllResults.Single().AbsolutePath, actions.LastAction);
        string? error = null; results.ActionFailed += text => error = text; actions.Fail = true;
        results.OpenCommand.Execute(results.AllResults.Single());
        Assert.Contains("Synthetic shell failure", error);
    }
    [Fact]
    public void ExtensionFiltersApplyOnlyToFilesAndTypeFilterIsIndependent()
    {
        var results = new ResultsViewModel(new TestActions());
        var request = SearchRequest.Single(Data.Root, "item");
        var folder = Data.File("item.folder", "item") with { Type = EntryType.Directory, Size = null, Extension = "" };
        results.Begin(request, false); results.Complete(Data.Report(request, [Data.File("item.png", "item"), Data.File("item.ai", "item"), folder]));
        results.FilterExtensions.Single(x => x.Extension == ".png").IsSelected = true;
        Assert.Equal(2, results.VisibleResults.Count);
        results.EntryFilter = EntryFilter.Folders; Assert.Equal(folder, Assert.Single(results.VisibleResults).Result);
    }
}
