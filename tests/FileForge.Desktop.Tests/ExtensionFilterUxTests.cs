using FileForge.Core.Matching;
using FileForge.Core.Models;
using FileForge.Desktop.ViewModels;
namespace FileForge.Desktop.Tests;

public sealed class ExtensionFilterUxTests
{
    private static void Select(ExtensionSelectorViewModel selector,string extensions)
    { selector.CustomText=extensions;selector.AddCustomCommand.Execute(null); }

    [Fact] public void FixedRolesHaveDifferentEmptyMeaningsAndOpeningDoesNotChangeFilters()
    {
        var filters=new ExtensionFiltersViewModel();var changed=0;filters.Changed+=()=>changed++;
        Assert.Equal("Search these formats",filters.Include.Heading);Assert.Equal("Ignore these formats",filters.Exclude.Heading);
        Assert.Equal("All file extensions",filters.Include.Summary);Assert.Equal("None ignored",filters.Exclude.Summary);
        filters.Include.IsExpanded=true;filters.Exclude.IsExpanded=true;
        Assert.False(filters.Include.IsExpanded);Assert.True(filters.Exclude.IsExpanded);
        filters.Include.IsExpanded=true;Assert.False(filters.Exclude.IsExpanded);Assert.Equal(0,changed);
        Assert.False(filters.HasConflicts);Assert.Equal("All file formats",filters.EffectiveSummary);
    }
    [Fact] public void ScreenshotConflictIsExplicitAndResolutionKeepsOtherExclusions()
    {
        var config=new SearchConfigurationViewModel();Select(config.Extensions,"png,jpg");Select(config.ExcludedExtensions,"png,jpg,psd");
        Assert.True(config.ExtensionFilters.HasConflicts);Assert.Contains(".png, .jpg",config.ExtensionFilters.ConflictMessage);
        Assert.Contains("No file formats",config.ExtensionFilters.EffectiveSummary);
        Assert.False(new NameFilter(config.GetOptions()).Allows("1275 A.png",".png",EntryType.File));
        config.ExtensionFilters.AllowIncludedFormatsCommand.Execute(null);
        Assert.Equal(new[]{"png","jpg"},config.Extensions.GetExtensions());Assert.Equal(new[]{"psd"},config.ExcludedExtensions.GetExtensions());
        Assert.False(config.ExtensionFilters.HasConflicts);Assert.False(config.ExtensionFilters.AllowIncludedFormatsCommand.CanExecute(null));
        var filter=new NameFilter(config.Snapshot().Options);Assert.True(filter.Allows("1275 A.png",".png",EntryType.File));Assert.True(filter.Allows("1275 A.jpg",".jpg",EntryType.File));Assert.False(filter.Allows("1275 A.psd",".psd",EntryType.File));
    }
    [Fact] public void OverlapIsDetectedForCustomFormatsAndRemovableChips()
    {
        var filters=new ExtensionFiltersViewModel();Select(filters.Include,".CUSTOM");Select(filters.Exclude,"custom");Assert.True(filters.HasConflicts);
        Assert.Single(filters.Exclude.Selected).RemoveCommand.Execute(null);Assert.False(filters.HasConflicts);Assert.Contains(".custom",filters.EffectiveSummary);
    }
    [Fact] public void IgnoreOnlyMeansAllOtherFormatsAndClearingOneRoleKeepsTheOther()
    {
        var filters=new ExtensionFiltersViewModel();Select(filters.Exclude,"psd");Assert.Equal("All formats except .psd",filters.EffectiveSummary);
        Select(filters.Include,"png jpg");filters.Include.ClearCommand.Execute(null);Assert.Equal(new[]{"psd"},filters.Exclude.GetExtensions());
        filters.Exclude.ClearCommand.Execute(null);Assert.Equal("All file formats",filters.EffectiveSummary);
    }
    [Fact] public void ResultConflictResolutionRestoresImagesWithoutRescanOrLosingSelection()
    {
        var engine=new StubEngine();var main=Data.CreateMain(engine);var results=main.Results;var request=SearchRequest.Single(Data.Root,"1275 A");
        results.Begin(request,true);results.Complete(Data.Report(request,[Data.File("1275 A.png","1275 A"),Data.File("1275 A.jpg","1275 A"),Data.File("1275 A.psd","1275 A")]));results.SelectAllCommand.Execute(null);
        Select(results.IncludedExtensions,"png jpg");Select(results.ExcludedExtensions,"png jpg psd");Assert.Empty(results.VisibleResults);Assert.Equal(3,results.HiddenSelected);
        results.ExtensionFilters.AllowIncludedFormatsCommand.Execute(null);Assert.Equal(2,results.VisibleResults.Count);Assert.Equal(3,results.SelectedFiles);Assert.Equal(1,results.HiddenSelected);Assert.Equal(3,results.AllResults.Count);Assert.Empty(results.UnmatchedGroups);Assert.Equal(0,engine.Calls);
    }
}
