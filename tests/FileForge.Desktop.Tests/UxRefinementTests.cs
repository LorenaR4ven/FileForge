using FileForge.Core.Models;
using FileForge.Desktop.Converters;
using FileForge.Desktop.Models;
using FileForge.Desktop.ViewModels;

namespace FileForge.Desktop.Tests;

public sealed class UxRefinementTests
{
    [Fact]
    public void CompactCountersDoNotShowZeroDiagnosticsOrAnEmptyFieldWarning()
    {
        var config = new SearchConfigurationViewModel();
        Assert.Empty(config.InputSummary);
        config.SingleText = "044"; Assert.Equal("1 term", config.InputSummary);
        config.ModeIndex = 1; config.BulkText = "044\n1294"; Assert.Equal("2 terms", config.InputSummary);
        config.BulkText += "\n044"; Assert.Equal("2 terms · 1 duplicate", config.InputSummary);
        config.BulkText += "\n"; Assert.Equal("2 terms · 1 duplicate · 1 empty", config.InputSummary);
    }
    [Fact]
    public void AdvancedControlsAreContextualWithoutDiscardingTheirValues()
    {
        var config = new SearchConfigurationViewModel { SourcePath = Data.Root, SingleText = "044" };
        Assert.False(config.ShowRegexOptions); Assert.False(config.ShowExactOption);
        config.MatchMode = MatchMode.Regex; config.RegexTimeoutText = "invalid";
        Assert.True(config.ShowRegexOptions); Assert.NotNull(config.Validate());
        config.MatchMode = MatchMode.Contains;
        Assert.False(config.ShowRegexOptions); Assert.Null(config.Validate());
        Assert.Equal("invalid", config.RegexTimeoutText);
        config.MatchMode = MatchMode.Exact; config.ExactIncludesExtension = true;
        Assert.True(config.ShowExactOption);
        config.Target = ResultTypes.Directories; Assert.False(config.ShowExactOption);
        Assert.True(config.ExactIncludesExtension);
    }
    [Fact]
    public void LayoutStateDoesNotInvalidateAnExecutedSearchOrDiscardInputs()
    {
        var main = Data.CreateMain(new StubEngine());
        main.Configuration.BulkText = "044\n1294";
        main.Workspace.SidebarWidth = 347;
        main.Workspace.ToggleSidebarCommand.Execute(null);
        Assert.False(main.Workspace.IsSidebarOpen);
        main.Workspace.ToggleSidebarCommand.Execute(null);
        Assert.True(main.Workspace.IsSidebarOpen); Assert.Equal(347, main.Workspace.SidebarWidth);
        Assert.Equal("044\n1294", main.Configuration.BulkText); Assert.False(main.ConfigurationChanged);
        main.Workspace.BulkEditorHeight = 900; Assert.Equal(600, main.Workspace.BulkEditorHeight);
        main.Workspace.BulkEditorHeight = 2; Assert.Equal(100, main.Workspace.BulkEditorHeight);
    }
    [Theory]
    [InlineData(".png", FileIconKind.Image)]
    [InlineData(".PDF", FileIconKind.Document)]
    [InlineData(".xlsx", FileIconKind.Spreadsheet)]
    [InlineData(".zip", FileIconKind.Archive)]
    [InlineData(".mp4", FileIconKind.Video)]
    [InlineData(".wav", FileIconKind.Audio)]
    [InlineData(".ai", FileIconKind.Illustrator)]
    [InlineData(".psd", FileIconKind.Photoshop)]
    [InlineData(".indd", FileIconKind.InDesign)]
    [InlineData(".cdr", FileIconKind.CorelDraw)]
    [InlineData(".unknown", FileIconKind.Generic)]
    public void IconsUseMetadataAndFrozenReusableVectors(string extension, FileIconKind expected)
    {
        Assert.Equal(expected, FileIconCatalog.Classify(extension, EntryType.File));
        Assert.Equal(FileIconKind.Folder, FileIconCatalog.Classify(extension, EntryType.Directory));
        var icon = FileIconConverter.GetIcon(expected);
        Assert.True(icon.IsFrozen); Assert.Same(icon, FileIconConverter.GetIcon(expected));
    }
    [Fact]
    public void RelativeLocationDoesNotAlterAbsoluteActionTargets()
    {
        var original = Data.File("044.psd", "044") with { RelativePath = Path.Combine("Editables", "PSD", "044.psd") };
        var item = new ResultItemViewModel(original);
        Assert.Equal(Path.Combine("Editables", "PSD"), item.Location);
        Assert.Equal(original.AbsolutePath, item.AbsolutePath);
        Assert.Equal("Root", new ResultItemViewModel(Data.File("044.png", "044")).Location);
        var actions = new TestActions(); var results = new ResultsViewModel(actions);
        results.Begin(SearchRequest.Single(Data.Root, "044"), true); results.AddBatch([original]);
        results.CopyPathCommand.Execute(results.AllResults.Single());
        Assert.Equal(original.AbsolutePath, actions.LastAction);
        results.RevealCommand.Execute(results.AllResults.Single());
        Assert.Equal("Reveal:" + original.AbsolutePath, actions.LastAction);
    }
    [Fact]
    public void FullRowCtrlAndShiftSelectionDoNotRebuildProjectionsOrOpenFiles()
    {
        var actions = new TestActions(); var results = new ResultsViewModel(actions);
        var request = SearchRequest.Single(Data.Root, "044");
        results.Begin(request, true);
        results.Complete(Data.Report(request, Enumerable.Range(0, 5).Select(i => Data.File($"044-{i}.png", "044")).ToArray()));
        var resets = 0;
        results.GroupedRows.CollectionChanged += (_, _) => resets++;
        results.VisibleResults.CollectionChanged += (_, _) => resets++;
        var rows = results.VisibleResults.ToArray();
        results.SelectRow(rows[1], rows, false, false); Assert.Equal(1, results.SelectedFiles);
        results.SelectRow(rows[3], rows, false, true); Assert.Equal(3, results.SelectedFiles);
        results.SelectRow(rows[0], rows, true, false); Assert.Equal(4, results.SelectedFiles);
        results.SelectRow(rows[2], rows, true, false); Assert.Equal(3, results.SelectedFiles);
        results.ToggleRow(rows[4]); Assert.Equal(4, results.SelectedFiles);
        Assert.Equal(0, resets); Assert.Null(actions.LastAction);
        Assert.Null(results.Groups.Single().IsChecked);
        results.IsGrouped = false; Assert.Equal(4, results.SelectedFiles);
    }
    [Fact]
    public void FiltersHaveAnActiveIndicatorAndClosingTheirPanelPreservesSelection()
    {
        var results = new ResultsViewModel(new TestActions());
        var request = SearchRequest.Single(Data.Root, "044");
        results.Begin(request, true); results.Complete(Data.Report(request, [Data.File("044.png", "044"), Data.File("044.ai", "044")]));
        results.SelectAllCommand.Execute(null);
        Assert.False(results.HasAdvancedFilters);
        results.FilterName = ".png"; Assert.True(results.HasFilters); Assert.False(results.HasAdvancedFilters);
        results.FilterTerm = "044"; Assert.True(results.HasAdvancedFilters); Assert.Equal("Active", results.AdvancedFilterSummary);
        results.IsFilterPanelOpen = true; results.IsFilterPanelOpen = false;
        Assert.Equal(2, results.SelectedFiles); Assert.Equal(1, results.HiddenSelected);
        results.ClearFiltersCommand.Execute(null); Assert.False(results.HasFilters); Assert.Equal(2, results.SelectedFiles);
    }
    [Fact]
    public void CategoryCountersAndGroupDescriptionsAvoidRedundantVisibleCounts()
    {
        var selector = new ExtensionSelectorViewModel(); var category = selector.Categories[0];
        Assert.Equal("0/8", category.SelectionCount);
        category.Options[0].IsSelected = true; category.Options[1].IsSelected = true;
        Assert.Equal("2/8", category.SelectionCount); Assert.Null(category.IsChecked);
        var results = new ResultsViewModel(new TestActions()); var request = SearchRequest.Single(Data.Root, "044");
        results.Begin(request, true); results.Complete(Data.Report(request, [Data.File("044.png", "044"), Data.File("044.ai", "044")]));
        Assert.Equal("2 files", results.Groups.Single().Description);
        results.FilterName = ".png"; Assert.Equal("2 files · 1 visible", results.Groups.Single().Description);
    }
    [Fact]
    public void ToolbarActionsAndStatusAreContextual()
    {
        var results = new ResultsViewModel(new TestActions());
        Assert.False(results.SelectVisibleCommand.CanExecute(null)); Assert.False(results.ClearSelectionCommand.CanExecute(null));
        Assert.False(results.ClearFiltersCommand.CanExecute(null)); Assert.Empty(results.SelectionSummary);
        results.Begin(SearchRequest.Single(Data.Root, "044"), true); results.AddBatch([Data.File("044.png", "044")]);
        results.SelectVisibleCommand.Execute(null); Assert.Equal("1 file selected", results.SelectionSummary);
        Assert.True(results.ClearSelectionCommand.CanExecute(null));
        results.FilterName = "absent"; Assert.Contains("1 hidden by filters", results.SelectionSummary);
    }
}
