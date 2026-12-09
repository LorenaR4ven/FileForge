using FileForge.Core.Models;
using FileForge.Core.Transfers;
using FileForge.Desktop.Services;
using FileForge.Desktop.ViewModels;
using FileForge.Infrastructure.Transfers;

namespace FileForge.Desktop.Tests;

public sealed class TransferViewModelTests
{
    private static ResultsViewModel Selected(params SearchResult[] files)
    {
        var result=new ResultsViewModel(new TestActions(),new FakeClipboard()); var request=new SearchRequest(Data.Root,["001","002"],new());
        result.Begin(request,true); result.Complete(Data.Report(request,files)); result.SelectAllCommand.Execute(null); return result;
    }
    private static TransferViewModel Model(ResultsViewModel results,StubTransfer service,Func<int,bool>? confirm=null)
        => new(service,service,results,Data.Root,["001","002"],new TestActions(),confirm??(_=>true),(c,t)=>Task.FromResult(new ConflictDecision(ConflictChoice.Skip)));
    [Theory] [InlineData("Destination")] [InlineData("Organization")] [InlineData("Policy")] [InlineData("Scope")] [InlineData("Selection")]
    public async Task SettingsAndSelectionInvalidatePreview(string changed)
    {
        var results=Selected(Data.File("a.png","001"),Data.File("b.png","002")); var service=new StubTransfer(); using var model=Model(results,service); model.Destination=@"C:\SyntheticDestination";
        await model.PreviewAsync(); Assert.NotNull(model.Plan); Assert.True(model.ExecuteCommand.CanExecute(null));
        switch(changed)
        {
            case "Destination": model.Destination=@"C:\OtherDestination"; break;
            case "Organization": model.Organization=FolderOrganization.OriginalStructure; break;
            case "Policy": model.Policy=ConflictPolicy.Ask; break;
            case "Scope": model.VisibleOnly=true; break;
            default: results.ClearSelectionCommand.Execute(null); break;
        }
        Assert.Null(model.Plan); Assert.False(model.ExecuteCommand.CanExecute(null)); await model.ExecuteAsync(); Assert.Equal(0,service.Executions);
    }
    [Fact] public async Task SelectionChangesDuringPreviewCannotInstallStalePlan()
    {
        var results=Selected(Data.File("a.png","001")); var service=new StubTransfer { Pending=new(TaskCreationOptions.RunContinuationsAsynchronously) }; using var model=Model(results,service); model.Destination=@"C:\Destination";
        var task=model.PreviewAsync(); results.ClearSelectionCommand.Execute(null); service.Pending.SetResult(service.CreatePlan(service.Request!)); await task;
        Assert.Null(model.Plan); Assert.Contains("changed",model.Message); Assert.False(model.ExecuteCommand.CanExecute(null));
    }
    [Fact] public async Task HiddenSelectionScopeCountsTermsAndPreservesGlobalSelectionAcrossViews()
    {
        var results=Selected(Data.File("a.png","001","002"),Data.File("b.png","002")); results.FilterName="a.png";
        using var model=Model(results,new()); Assert.Contains("1 selected item",model.HiddenSelectionWarning); Assert.Contains("1 files",model.SelectionSummary);
        model.VisibleOnly=false;Assert.Contains("2 files",model.SelectionSummary);
        model.VisibleOnly=true; Assert.Contains("1 files",model.SelectionSummary); Assert.Contains("2 associated terms",model.SelectionSummary);
        results.IsGrouped=false; Assert.Equal(2,results.SelectedResults().Count); Assert.Single(results.SelectedResults(true));
        model.Destination=@"C:\Destination"; await model.PreviewAsync(); Assert.Single(model.Plan!.Items);
    }
    [Fact] public void DirectoriesDisableExtensionOrganizationWithExplanation()
    {
        var directory=Data.File("folder","001") with { Type=EntryType.Directory,Size=null }; var results=Selected(directory);
        using var model=Model(results,new()); Assert.False(model.CanGroupByExtension); Assert.DoesNotContain(model.Organizations,x=>x.Value==FolderOrganization.Extension); Assert.Contains("unavailable",model.ExtensionExplanation);
    }
    [Fact] public async Task ReplaceRequiresConfirmationAndRejectionDoesNotExecute()
    {
        var results=Selected(Data.File("a.png","001")); var service=new StubTransfer(); var confirmations=0;
        using var model=Model(results,service,_=>{ confirmations++; return false; }); model.Destination=@"C:\Destination"; model.Policy=ConflictPolicy.Replace;
        await model.PreviewAsync(); await model.ExecuteAsync(); Assert.Equal(1,confirmations); Assert.Equal(0,service.Executions); Assert.NotNull(model.Plan);
    }
    [Fact] public async Task ReportShowsRealServiceResultsAndCanBeCopiedWithoutPersistentHistory()
    {
        var results=Selected(Data.File("a.png","001")); var service=new StubTransfer(); var actions=new TestActions();
        using var model=new TransferViewModel(service,service,results,Data.Root,["001"],actions,_=>true,(c,t)=>Task.FromResult(new ConflictDecision(ConflictChoice.Skip)));
        model.Destination=@"C:\Destination"; await model.PreviewAsync(); await model.ExecuteAsync();
        Assert.True(model.HasReport); Assert.Null(model.Plan); Assert.Equal(1,model.Report!.FilesCopied); Assert.Contains("Files copied: 1",model.Message);
        model.CopyReportCommand.Execute(null); Assert.Contains("FileForge copy report",actions.LastAction); Assert.False(model.PreviewCommand.CanExecute(null)); Assert.False(model.CanConfigure);
    }
    [Fact] public async Task CancelWaitsForAcknowledgementAndKeepsPartialReport()
    {
        var results=Selected(Data.File("a.png","001")); var service=new StubTransfer { WaitForCancel=true }; using var model=Model(results,service); model.Destination=@"C:\Destination";
        await model.PreviewAsync(); var running=model.ExecuteAsync(); Assert.True(model.IsBusy); model.CancelCommand.Execute(null); Assert.True(model.IsCancelling); Assert.True(model.IsBusy);
        await running; Assert.False(model.IsBusy); Assert.Equal(TransferStatus.Cancelled,model.Report!.Status); Assert.Equal(1,model.Report.NotProcessed);
    }
    [Fact] public async Task ClipboardUsesUniqueSharedPathsAndReportsFailuresWithoutReplacingCopyPath()
    {
        var clipboard=new FakeClipboard(); var actions=new TestActions(); var results=new ResultsViewModel(actions,clipboard); string? notice=null; string? error=null;
        results.ActionSucceeded+=s=>notice=s; results.ActionFailed+=s=>error=s;
        var request=new SearchRequest(Data.Root,["001","002"],new()); results.Begin(request,true);
        results.Complete(Data.Report(request,[Data.File("a.png","001","002"),Data.File("b.png","002")])); results.SelectAllCommand.Execute(null);
        await results.CopyFilesCommand.ExecuteAsync(null); Assert.Equal(2,clipboard.Files!.Count); Assert.Contains("2 item",notice); Assert.Contains("Explorer",notice);
        results.IsGrouped=false; Assert.Equal(2,results.SelectedFiles); results.CopyPathCommand.Execute(results.AllResults.First()); Assert.Equal(results.AllResults.First().AbsolutePath,actions.LastAction);
        clipboard.Fail=true; await results.CopyFilesCommand.ExecuteAsync(null); Assert.Contains("Could not copy files",error);
        results.OperationsEnabled=false; Assert.False(results.CopyFilesCommand.CanExecute(null)); Assert.False(results.CopyToFolderCommand.CanExecute(null));
    }
    [Fact] public void CopyToFolderIsExplicitAndDisabledWithoutSelection()
    {
        var results=Selected(Data.File("a.png","001")); var calls=0; results.CopyToFolderRequested+=()=>calls++;
        Assert.True(results.CopyToFolderCommand.CanExecute(null)); results.CopyToFolderCommand.Execute(null); Assert.Equal(1,calls);
        results.ClearSelectionCommand.Execute(null); Assert.False(results.CopyToFolderCommand.CanExecute(null)); Assert.False(results.CopyFilesCommand.CanExecute(null));
    }
    [Fact] public async Task ClipboardValidationChecksExistenceAndDeduplicatesBeforePublishing()
    {
        var root=Path.Combine(Path.GetTempPath(),"FileForge-clipboard-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); var path=Path.Combine(root,"synthetic.txt"); File.WriteAllText(path,"synthetic");
        try
        {
            var clipboard=new WindowsFileClipboard(); var paths=await clipboard.ValidateAsync([path,path]); Assert.Single(paths);
            await Assert.ThrowsAsync<FileNotFoundException>(()=>clipboard.ValidateAsync([Path.Combine(root,"missing.txt")]));
        }
        finally { Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())),Path.GetDirectoryName(Path.GetFullPath(root))); Assert.StartsWith("FileForge-clipboard-",Path.GetFileName(root)); Directory.Delete(root,true); }
    }
    [Fact] public async Task RealSearchSnapshotIntegratesWithTransferAndIgnoresLaterSearchLocationEdits()
    {
        var root=Path.Combine(Path.GetTempPath(),"FileForge-transfer-ui-"+Guid.NewGuid().ToString("N")); var source=Path.Combine(root,"source"); var dest=Path.Combine(root,"dest"); Directory.CreateDirectory(source); File.WriteAllText(Path.Combine(source,"001.txt"),"synthetic integration");
        try
        {
            var main=new MainViewModel(new FileForge.Infrastructure.Search.FileSearchEngine(),new ImmediateDispatcher(),new AcceptSource(),new TestActions());
            main.Configuration.SourcePath=source; main.Configuration.SingleText="001"; await main.SearchAsync(); main.Results.SelectAllCommand.Execute(null); main.Configuration.SourcePath=@"C:\DifferentEditedPath";
            var service=new FileTransferService(); using var model=new TransferViewModel(service,service,main.Results,main.ExecutedRequest!.SourcePath,["001"],new TestActions(),_=>true,(c,t)=>Task.FromResult(new ConflictDecision(ConflictChoice.Skip)));
            model.Destination=dest; model.Organization=FolderOrganization.OriginalStructure; await model.PreviewAsync(); Assert.True(model.Plan!.CanExecute); await model.ExecuteAsync();
            Assert.Equal(1,model.Report!.FilesCopied); Assert.Equal("synthetic integration",File.ReadAllText(Path.Combine(dest,"001.txt"))); Assert.True(File.Exists(Path.Combine(source,"001.txt")));
        }
        finally { Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())),Path.GetDirectoryName(Path.GetFullPath(root))); Assert.StartsWith("FileForge-transfer-ui-",Path.GetFileName(root)); Directory.Delete(root,true); }
    }
    private sealed class FakeClipboard : IFileClipboard
    {
        public IReadOnlyList<string>? Files; public bool Fail;
        public Task<IReadOnlyList<string>> ValidateAsync(IEnumerable<string> paths) => Task.FromResult<IReadOnlyList<string>>(paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        public void SetFiles(IReadOnlyList<string> paths) { if(Fail) throw new InvalidOperationException("Synthetic clipboard busy"); Files=paths; }
    }
    private sealed class StubTransfer : ITransferPlanner,ITransferExecutor
    {
        public TransferRequest? Request; public int Executions; public TaskCompletionSource<TransferPlan>? Pending; public bool WaitForCancel;
        public TransferPlan CreatePlan(TransferRequest request) => new(request.SourceRoot,request.Destination,request.Organization,request.ConflictPolicy,
            request.Selection.Select((x,i)=>new TransferItem(i,x.AbsolutePath,Path.Combine(request.Destination,x.Name),x.Type,x.Size,x.LastModifiedUtc?.UtcDateTime,request.ConflictPolicy==ConflictPolicy.Replace?PlannedAction.Replace:PlannedAction.ReadyToCopy,"",x.MatchedTerms.First())),[],true);
        public Task<TransferPlan> PlanAsync(TransferRequest request,CancellationToken cancellationToken=default) { Request=request; return Pending?.Task ?? Task.FromResult(CreatePlan(request)); }
        public async Task<TransferReport> ExecuteAsync(TransferPlan plan,bool replacementConfirmed=false,ConflictResolver? resolveConflict=null,IProgress<TransferProgress>? progress=null,CancellationToken cancellationToken=default)
        {
            Executions++; if(WaitForCancel) { try { await Task.Delay(Timeout.Infinite,cancellationToken); } catch(OperationCanceledException) { } }
            return new(plan.Destination,WaitForCancel?TransferStatus.Cancelled:TransferStatus.Completed,plan.Items.Select(x=>new TransferItemResult(x,x.Destination,WaitForCancel?TransferOutcome.NotProcessed:TransferOutcome.Copied,WaitForCancel?0:x.Size??0,"Synthetic transfer service outcome")).ToArray(),WaitForCancel?0:plan.EstimatedBytes,TimeSpan.FromSeconds(1));
        }
    }
}