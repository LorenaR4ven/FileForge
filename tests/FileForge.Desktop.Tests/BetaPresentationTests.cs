using FileForge.Core.Models;
using FileForge.Desktop.ViewModels;
using FileForge.Desktop.Services;
using FileForge.Infrastructure.Deployment;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace FileForge.Desktop.Tests;
public sealed class BetaPresentationTests
{
    private sealed class Clipboard:IFileClipboard
    {
        public IReadOnlyList<string> Paths {get;private set;}=Array.Empty<string>();
        public Task<IReadOnlyList<string>> ValidateAsync(IEnumerable<string> paths)=>Task.FromResult<IReadOnlyList<string>>(paths.ToArray());
        public void SetFiles(IReadOnlyList<string> paths)=>Paths=paths;
    }
    [Fact]public async Task HiddenSelectedFilesRequireExplicitClipboardOptIn()
    {
        var clipboard=new Clipboard();var vm=new ResultsViewModel(new TestActions(),clipboard);var request=SearchRequest.Single(Data.Root,"1271");
        vm.Begin(request,true);vm.Complete(Data.Report(request,[Data.File("1271.png","1271"),Data.File("1271 (Post).psd","1271")]));vm.SelectAllCommand.Execute(null);
        vm.ExcludedExtensions.CustomText="psd";vm.ExcludedExtensions.AddCustomCommand.Execute(null);
        Assert.Single(vm.VisibleResults);Assert.Equal(1,vm.HiddenSelected);Assert.Equal(2,vm.AllResults.Count);Assert.Empty(vm.UnmatchedGroups);
        await vm.CopyFilesCommand.ExecuteAsync(null);Assert.Single(clipboard.Paths);Assert.EndsWith("1271.png",clipboard.Paths[0]);
        vm.IncludeHiddenClipboard=true;await vm.CopyFilesCommand.ExecuteAsync(null);Assert.Equal(2,clipboard.Paths.Count);
        vm.RemoveHiddenSelectionCommand.Execute(null);Assert.Equal(0,vm.HiddenSelected);Assert.Equal(1,vm.SelectedFiles);
    }
    [Fact]public void InvalidVisualPatternDisablesCopyAndCanBeClearedWithoutLosingResults()
    {
        var results=new ResultsViewModel(new TestActions(),new Clipboard());var request=SearchRequest.Single(Data.Root,"1271");results.Begin(request,true);results.Complete(Data.Report(request,[Data.File("1271.png","1271")]));results.SelectAllCommand.Execute(null);
        results.NameFilters.PatternMode=MatchMode.Regex;results.NameFilters.PatternText="[";Assert.NotEmpty(results.FilterError);Assert.True(results.ClearFiltersCommand.CanExecute(null));Assert.False(results.CopyFilesCommand.CanExecute(null));Assert.False(results.CopyToFolderCommand.CanExecute(null));Assert.Single(results.AllResults);
        results.ClearFiltersCommand.Execute(null);Assert.Empty(results.FilterError);Assert.True(results.CopyFilesCommand.CanExecute(null));
    }
    [Fact]public void VisualParenthesesAndNegativeChipsPreserveFoundGroupStatus()
    {
        var vm=new ResultsViewModel(new TestActions());var request=SearchRequest.Single(Data.Root,"1271");vm.Begin(request,true);vm.Complete(Data.Report(request,[Data.File("1271 (Arte).png","1271")]));
        vm.NameFilters.ExcludeParentheses=true;Assert.Empty(vm.VisibleResults);Assert.Equal(TermStatus.SingleMatch,Assert.Single(vm.Groups).Status);Assert.Empty(vm.UnmatchedGroups);
        vm.NameFilters.ExcludeParentheses=false;vm.NameFilters.NegativeText="Arte;Post";vm.NameFilters.AddCommand.Execute(null);Assert.Empty(vm.VisibleResults);
        vm.ClearFiltersCommand.Execute(null);Assert.Single(vm.VisibleResults);vm.ShowThumbnails=true;Assert.Single(vm.AllResults);
    }
    [Fact]public void ActiveSearchFiltersDefaultTransferToVisibleScope()
    {
        var results=new ResultsViewModel(new TestActions());results.Begin(SearchRequest.Single(Data.Root,"1271"),true);results.AddBatch([Data.File("1271.png","1271")]);results.SelectAllCommand.Execute(null);results.FilterName="png";
        var service=new FileForge.Infrastructure.Transfers.FileTransferService();using var vm=new TransferViewModel(service,service,results,Data.Root,["1271"],new TestActions(),_=>false,(_,_)=>throw new InvalidOperationException());Assert.True(vm.VisibleOnly);
        vm.QuickCopy=true;Assert.Equal(FileForge.Core.Transfers.ConflictPolicy.Skip,vm.Policy);Assert.Equal(FileForge.Core.Transfers.FolderOrganization.SingleFolder,vm.Organization);
    }
    [Fact]public void BackgroundVerbHasNoSelectionModelWhileBothCommandsRemainQuoted()
    {
        var target=@"C:\Synthetic\Árvore 日本語\FileForge";var selected=ExplorerRegistration.Context(target,false);var background=ExplorerRegistration.Context(target,true);
        Assert.Equal("Single",selected.Values["MultiSelectModel"]);Assert.False(background.Values.ContainsKey("MultiSelectModel"));Assert.Contains("%V",(string)background.Children["command"].Values[""]);Assert.Contains("%1",(string)selected.Children["command"].Values[""]);
    }
    [Fact]public async Task ThumbnailCancellationFallbackAndCacheAreBounded()
    {
        var service=new ThumbnailService();using var cancellation=new CancellationTokenSource();cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.GetAsync(Data.File("missing.png","1271"),cancellation.Token));
        Assert.Null(await service.GetAsync(Data.File("missing.png","1271"),TestContext.Current.CancellationToken));
        var bitmap=BitmapSource.Create(1,1,96,96,PixelFormats.Pbgra32,null,new byte[]{1,2,3,255},4);bitmap.Freeze();
        for(var i=0;i<ThumbnailService.MaximumEntries+30;i++)service.Remember(i.ToString(),bitmap);
        Assert.Equal(ThumbnailService.MaximumEntries,service.CachedEntries);
    }
    [Fact]public async Task ObsoleteQueuedAndRunningThumbnailRequestsAreCancelledWithoutCaching()
    {
        using var release=new ManualResetEventSlim();var started=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var calls=0;
        var bitmap=BitmapSource.Create(1,1,96,96,PixelFormats.Pbgra32,null,new byte[4],4);bitmap.Freeze();
        var service=new ThumbnailService((_,_)=>{if(Interlocked.Increment(ref calls)==2)started.TrySetResult();release.Wait(TestContext.Current.CancellationToken);return bitmap;});
        using var cancellation=new CancellationTokenSource();
        var one=service.GetAsync(Data.File("one.png","one"),cancellation.Token);var two=service.GetAsync(Data.File("two.png","two"),cancellation.Token);
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10),TestContext.Current.CancellationToken);var queued=service.GetAsync(Data.File("three.png","three"),cancellation.Token);cancellation.Cancel();release.Set();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>one);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>two);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>queued);Assert.Equal(2,calls);Assert.Equal(0,service.CachedEntries);
        }
        finally{release.Set();}
    }
    [Fact]public async Task LocalThumbnailIsReducedFrozenAndDoesNotModifySource()
    {
        var path=Path.Combine(Path.GetTempPath(),"FileForge-thumbnail-"+Guid.NewGuid().ToString("N")+".png");
        try
        {
            var bitmap=BitmapSource.Create(400,200,96,96,PixelFormats.Bgra32,null,new byte[400*200*4],1600);bitmap.Freeze();var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(path))encoder.Save(file);
            var before=System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path));var info=new FileInfo(path);var result=new SearchResult(info.Name,path,info.Name,".png",EntryType.File,info.Length,info.LastWriteTimeUtc,["image"]);
            var service=new ThumbnailService();var image=await service.GetAsync(result,TestContext.Current.CancellationToken);Assert.NotNull(image);Assert.True(image.IsFrozen);Assert.Equal(64,image.PixelWidth);Assert.Equal(32,image.PixelHeight);Assert.Same(image,await service.GetAsync(result,TestContext.Current.CancellationToken));Assert.Equal(before,System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)));
        }
        finally{Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetTempPath()),Path.GetDirectoryName(Path.GetFullPath(path)));if(File.Exists(path))File.Delete(path);}
    }
}
