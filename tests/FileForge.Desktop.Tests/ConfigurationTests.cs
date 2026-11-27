using FileForge.Core.Models;
using FileForge.Desktop.ViewModels;

namespace FileForge.Desktop.Tests;
public sealed class ConfigurationTests
{
    [Fact]
    public void SwitchingModesPreservesTextAndIndependentMatchModes()
    {
        var config = new SearchConfigurationViewModel { SingleText = "001", BulkText = "044\n1294" };
        Assert.Equal(MatchMode.Contains, config.MatchMode);
        config.MatchMode = MatchMode.Exact;
        config.ModeIndex = 1;
        Assert.Equal(MatchMode.ProductCode, config.MatchMode);
        Assert.Equal(new[] { "044", "1294" }, config.GetTerms());
        config.MatchMode = MatchMode.Wildcard;
        config.ModeIndex = 0;
        Assert.Equal("001", config.SingleText);
        Assert.Equal(MatchMode.Exact, config.MatchMode);
        Assert.Equal("044\n1294", config.BulkText);
        Assert.Equal(ResultTypes.Files, config.Target);
        Assert.True(config.Recursive); Assert.True(config.IgnoreAccents); Assert.False(config.IncludeHidden);
    }

    [Theory]
    [InlineData("", "044", "Choose a search location.")]
    [InlineData(Data.Root, "  ", "nonempty")]
    [InlineData("bad\0path", "044", "Invalid search location")]
    public void InvalidInputsAreReported(string path, string term, string expected)
    {
        var config = new SearchConfigurationViewModel { SourcePath = path, SingleText = term };
        Assert.Contains(expected, config.Validate());
    }
    [Theory]
    [InlineData(MatchMode.Regex, "[", false)]
    [InlineData(MatchMode.Regex, @"^\d{3}", true)]
    [InlineData(MatchMode.Wildcard, "*.png", true)]
    public void PatternValidationUsesCore(MatchMode mode, string term, bool valid)
    {
        var config = new SearchConfigurationViewModel { SourcePath = Data.Root, SingleText = term, MatchMode = mode };
        Assert.Equal(valid, config.Validate() is null);
    }
    [Fact]
    public void InputCountsPreserveZerosAndDuplicates()
    {
        var config = new SearchConfigurationViewModel { ModeIndex = 1, BulkText = "001\t001\n\n002" };
        Assert.Equal("2 terms · 1 duplicate · 1 empty", config.InputSummary);
        Assert.Equal("001", config.Snapshot().Terms[0]);
    }
    [Fact]
    public void CategoriesSupportPartialSelectionAndRemovableChips()
    {
        var selector = new ExtensionSelectorViewModel();
        var images = selector.Categories[0];
        images.Options[0].IsSelected = true;
        Assert.Null(images.IsChecked); Assert.Single(selector.Selected);
        images.IsChecked = true;
        Assert.True(images.IsChecked); Assert.Equal(8, selector.Selected.Count);
        images.IsChecked = null; // The native three-state control cycles true -> null.
        Assert.False(images.IsChecked); Assert.Empty(selector.Selected);
        images.IsChecked = true;
        selector.Selected[0].RemoveCommand.Execute(null);
        Assert.Null(images.IsChecked); Assert.Equal(7, selector.Selected.Count);
        selector.ClearCommand.Execute(null);
        Assert.Empty(selector.Selected); Assert.Equal("All file extensions", selector.Summary);
    }
    [Fact]
    public void CustomExtensionsAcceptAllSeparatorsAndDeduplicateKnownFormats()
    {
        var selector = new ExtensionSelectorViewModel { CustomText = ".PNG, png; Foo\n.BAR\tfoo .unknown" };
        selector.AddCustomCommand.Execute(null);
        Assert.Equal(new[] { "png", "foo", "bar", "unknown" }, selector.GetExtensions());
        Assert.Equal(3, selector.Categories[^1].Options.Count);
        Assert.Empty(selector.Error);
    }
    [Theory]
    [InlineData("*")]
    [InlineData("../png")]
    [InlineData(".")]
    public void InvalidCustomExtensionsDoNotPartiallyApply(string value)
    {
        var selector = new ExtensionSelectorViewModel { CustomText = "png," + value };
        selector.AddCustomCommand.Execute(null);
        Assert.Empty(selector.Selected); Assert.NotEmpty(selector.Error);
    }
    [Fact]
    public void FolderOnlyDisablesButPreservesExtensionsAndSnapshotsAreIndependent()
    {
        var config = new SearchConfigurationViewModel();
        config.Extensions.Categories[0].Options[0].IsSelected = true;
        var snapshot = config.Snapshot();
        config.Target = ResultTypes.Directories;
        Assert.False(config.CanFilterExtensions);
        config.Target = ResultTypes.Both;
        Assert.True(config.CanFilterExtensions); Assert.Single(config.Extensions.Selected);
        config.Extensions.ClearCommand.Execute(null);
        Assert.Single(snapshot.Options.Extensions);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(double.NaN)]
    [InlineData(10001)]
    public void TimeoutMustBeFiniteAndBounded(double value)
    {
        var config = new SearchConfigurationViewModel { SourcePath = Data.Root, SingleText = "x", MatchMode = MatchMode.Regex, RegexTimeoutMilliseconds = value };
        Assert.NotNull(config.Validate());
    }
    [Fact]
    public void NonnumericTimeoutCannotSilentlyRetainAnEarlierValue()
    {
        var config = new SearchConfigurationViewModel { SourcePath = Data.Root, SingleText = "x", MatchMode = MatchMode.Regex, RegexTimeoutText = "invalid" };
        Assert.NotNull(config.Validate());
        Assert.Equal(TimeSpan.Zero, config.GetOptions().RegexTimeout);
    }
}
