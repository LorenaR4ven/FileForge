using FileForge.Core.Models;
using FileForge.Infrastructure.Search;
using FileForge.Infrastructure.IO;
using FileForge.Infrastructure.Transfers;
using FileForge.Core.Transfers;
namespace FileForge.IntegrationTests;
public sealed class BetaCorrectionTests
{
    [Theory][InlineData("1271")][InlineData("1271 A")][InlineData("1271 A - Toalha Junina")]
    public async Task ReferenceTermsFindAllFormatsAndParenthesesInStrictProductMode(string term)
    {
        using var tree=new TemporaryTree();foreach(var ext in new[]{"png","jpg","psd"})tree.File("1271 A - Toalha Junina."+ext);
        foreach(var suffix in new[]{"Arte","Liso sem Logo","Rolo Aberto","Post"})tree.File($"1271 A - Toalha Junina ({suffix}).png");
        var report=await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root,term,new(){Mode=MatchMode.ProductCode}),cancellationToken:TestContext.Current.CancellationToken);
        Assert.Equal(7,report.Results.Count);Assert.Empty(report.Errors);
    }
    [Fact]public async Task ExplicitPrefixOptionRecoversAlternateDescriptionsAndPreservesTermIdentity()
    {
        using var tree=new TemporaryTree();tree.File("001251 A - Retalhos Patch Floral (Arte).png");
        var request=SearchRequest.Single(tree.Root,"001251 A - Old description",new(){Mode=MatchMode.ProductCode});var engine=new FileSearchEngine();
        Assert.Empty((await engine.SearchAsync(request,cancellationToken:TestContext.Current.CancellationToken)).Results);
        var report=await engine.SearchAsync(request with{Options=request.Options with{ExtractProductCodePrefix=true}},cancellationToken:TestContext.Current.CancellationToken);
        Assert.Equal("001251 A - Old description",Assert.Single(report.Results).MatchedTerms[0]);
    }
    [Fact]public async Task SearchExclusionExplainsFilteredTermsAndDoesNotChangeSource()
    {
        using var tree=new TemporaryTree();var path=tree.File("1206 A - Cordel.psd","original");var stamp=File.GetLastWriteTimeUtc(path);
        var report=await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root,"1206",new(){ExcludedExtensions=["psd"]}),cancellationToken:TestContext.Current.CancellationToken);
        Assert.Equal(1,report.FilteredOutCount);Assert.Equal(TermStatus.FilteredOut,Assert.Single(report.Terms).Status);Assert.Equal(0,report.Summary.NotFoundTerms);Assert.Equal("original",File.ReadAllText(path));Assert.Equal(stamp,File.GetLastWriteTimeUtc(path));
    }
    [Fact]public async Task NegativeRegexTimeoutProducesUnresolvedInsteadOfFalseAbsence()
    {
        using var tree=new TemporaryTree();tree.File(new string('a',200)+"!.png");
        var report=await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root,"a",new(){ExcludePatterns=["^(a+)+$"],ExcludePatternMode=MatchMode.Regex,RegexTimeout=TimeSpan.FromMilliseconds(1)}),cancellationToken:TestContext.Current.CancellationToken);
        Assert.Equal(SearchStatus.CompletedWithErrors,report.Summary.Status);Assert.Equal(TermStatus.Unresolved,Assert.Single(report.Terms).Status);Assert.Contains(report.Errors,x=>x.Code=="NegativeRegexTimeout");
    }
    [Fact]public async Task ExcludedDirectoriesDoNotPruneTheirChildren()
    {
        using var tree=new TemporaryTree();tree.File("Arte/1206 - Cordel.png");
        var report=await new FileSearchEngine().SearchAsync(SearchRequest.Single(tree.Root,"1206",new(){NameExcludes=["Arte"]}),cancellationToken:TestContext.Current.CancellationToken);Assert.Single(report.Results);
    }
    [Theory][InlineData(0x9000001Au)][InlineData(0x9000101Au)][InlineData(0x9000F01Au)]
    public void KnownCloudTagsAreNotRedirectingLinks(uint tag)
    {
        Assert.Equal(EntryAvailability.OnDemand,ProviderEntries.Classify(FileAttributes.ReparsePoint|FileAttributes.Offline,tag));
        Assert.Equal(EntryAvailability.CloudDirectory,ProviderEntries.Classify(FileAttributes.ReparsePoint|FileAttributes.Directory,tag));
    }
    [Theory][InlineData(0xA000000Cu)][InlineData(0xA0000003u)]public void RedirectingLinksRemainUnsafe(uint tag)=>Assert.Equal(EntryAvailability.UnsafeLink,ProviderEntries.Classify(FileAttributes.ReparsePoint,tag));
    [Fact]public void UnknownReparseIsNotAssumedToBeCloud()=>Assert.Equal(EntryAvailability.UnknownReparse,ProviderEntries.Classify(FileAttributes.ReparsePoint,0x80000099));
    [Fact]public async Task SourceChangedDuringConflictDecisionIsRejectedBeforeAnyContentRead()
    {
        using var tree=new TemporaryTree();var source=tree.Folder("source");var path=tree.File("source/item.txt","original");var destination=tree.Folder("destination");var existing=tree.File("destination/item.txt","existing");var info=new FileInfo(path);
        var selected=new SearchResult(info.Name,path,info.Name,".txt",EntryType.File,info.Length,info.LastWriteTimeUtc,["item"]);var service=new FileTransferService();
        var plan=await service.PlanAsync(new(source,[selected],["item"],destination,FolderOrganization.SingleFolder,ConflictPolicy.Ask),TestContext.Current.CancellationToken);
        var report=await service.ExecuteAsync(plan,resolveConflict:(_,_)=>{File.WriteAllText(path,"Changed while a conflict prompt was pending");return Task.FromResult(new ConflictDecision(ConflictChoice.KeepBoth));},cancellationToken:TestContext.Current.CancellationToken);
        Assert.Equal(1,report.Failures);Assert.Equal(0,report.BytesWritten);Assert.Equal("existing",File.ReadAllText(existing));Assert.Single(Directory.GetFiles(destination));
    }
    [Fact]public async Task OfflineSourceIsPlannedForExplicitReadInsteadOfBlanketRejection()
    {
        using var tree=new TemporaryTree();var source=tree.Folder("source");var path=tree.File("source/on-demand.txt");var target=tree.Folder("target");
        File.SetAttributes(path,File.GetAttributes(path)|FileAttributes.Offline);
        try{var info=new FileInfo(path);var item=new SearchResult(info.Name,path,info.Name,".txt",EntryType.File,info.Length,info.LastWriteTimeUtc,["on-demand"]);var service=new FileTransferService();var plan=await service.PlanAsync(new(source,[item],["on-demand"],target,FolderOrganization.SingleFolder,ConflictPolicy.Skip),TestContext.Current.CancellationToken);Assert.Equal(PlannedAction.ReadyToCopy,Assert.Single(plan.Items).Action);}
        finally{File.SetAttributes(path,FileAttributes.Normal);}
    }
}
