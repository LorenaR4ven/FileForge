using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using FileForge.Core.Models;
using FileForge.Core.Transfers;
using FileForge.Infrastructure.Transfers;

namespace FileForge.IntegrationTests;

[CollectionDefinition("Transfers", DisableParallelization = true)] public sealed class TransferCollection;
[Collection("Transfers")]
public sealed class TransferTests
{
    private static SearchResult Result(string path, params string[] terms)
    {
        var dir = Directory.Exists(path); var file = dir ? null : new FileInfo(path);
        return new(Path.GetFileName(path), path, Path.GetFileName(path), Path.GetExtension(path), dir ? EntryType.Directory : EntryType.File,
            file?.Length, dir ? null : new DateTimeOffset(file!.LastWriteTimeUtc), terms.Length == 0 ? new[] { "001" } : terms);
    }
    private static TransferRequest Request(TemporaryTree tree, string destination, SearchResult[] items, FolderOrganization org = FolderOrganization.SingleFolder, ConflictPolicy policy = ConflictPolicy.Skip, string[]? terms = null)
        => new(tree.Root, items, terms ?? ["001", "002"], destination, org, policy);
    private static string Digest(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
    [Theory]
    [InlineData(FolderOrganization.SingleFolder, "001 item.txt")]
    [InlineData(FolderOrganization.SearchTerm, "001/001 item.txt")]
    [InlineData(FolderOrganization.Extension, "TXT/001 item.txt")]
    [InlineData(FolderOrganization.OriginalStructure, "source/deep/001 item.txt")]
    public async Task AllOrganizationsCopyIdenticalContentAndPreserveSource(FolderOrganization organization, string relative)
    {
        using var tree = new TemporaryTree(); var source = tree.File("source/deep/001 item.txt", "synthetic\0content\n");
        File.SetLastWriteTimeUtc(source, DateTime.UtcNow.AddDays(-3)); var before = Digest(source); var modified = File.GetLastWriteTimeUtc(source);
        var destination = Path.Combine(tree.Root, "new", "nested", "destination"); var service = new TestTransferService();
        var plan = await service.PlanAsync(Request(tree, destination, [Result(source)], organization));
        Assert.True(plan.CanExecute); Assert.False(Directory.Exists(destination));
        var report = await service.ExecuteAsync(plan);
        Assert.Equal(TransferStatus.Completed, report.Status); Assert.Equal(1, report.FilesCopied);
        var target = Path.Combine(destination, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert.Equal(before, Digest(target)); Assert.Equal(before, Digest(source)); Assert.Equal(modified, File.GetLastWriteTimeUtc(target));
        Assert.True(report.DirectoriesCreated >= 1); Assert.Empty(Directory.EnumerateFiles(destination, ".fileforge-*.tmp", SearchOption.AllDirectories));
    }
    [Fact] public async Task FirstOriginalTermPreservesZerosAndDoesNotDuplicateMultiAssociation()
    {
        using var tree = new TemporaryTree(); var file = tree.File("source/multi.png"); var service = new TestTransferService();
        var plan = await service.PlanAsync(Request(tree, Path.Combine(tree.Root,"dest"), [Result(file,"002","001")], FolderOrganization.SearchTerm));
        var row = Assert.Single(plan.Items); Assert.Equal("001", row.SearchTerm); Assert.Contains("Multiple terms", row.Message);
        Assert.EndsWith(Path.Combine("001","multi.png"), row.Destination); Assert.Equal(1, (await service.ExecuteAsync(plan)).FilesCopied);
    }
    [Fact] public async Task ExtensionlessFilesHaveNamedFolder()
    {
        using var tree = new TemporaryTree(); var file = tree.File("source/README"); var service = new TestTransferService();
        var plan = await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(file)],FolderOrganization.Extension));
        Assert.EndsWith(Path.Combine("No extension","README"),Assert.Single(plan.Items).Destination); Assert.Equal(1,(await service.ExecuteAsync(plan)).FilesCopied);
    }
    [Fact] public async Task DuplicateAndOverlappingSelectionIsDisclosedAndCopiedOnlyOnceIncludingEmptyDirectories()
    {
        using var tree = new TemporaryTree(); var file = tree.File("source/folder/child.txt"); tree.Folder("source/folder/empty");
        var service = new TestTransferService(); var dest = Path.Combine(tree.Root,"dest");
        var plan = await service.PlanAsync(Request(tree,dest,[Result(file),Result(file),Result(Path.GetDirectoryName(file)!)]));
        Assert.Contains(plan.Warnings,x=>x.Contains("duplicate")); Assert.Contains(plan.Items,x=>x.Message.Contains("overlap"));
        Assert.Single(plan.Items,x=>x.Type==EntryType.File && x.Action==PlannedAction.ReadyToCopy);
        var report=await service.ExecuteAsync(plan); Assert.Equal(1,report.FilesCopied); Assert.True(Directory.Exists(Path.Combine(dest,"folder","empty")));
        Assert.True(File.Exists(file)); Assert.Equal(plan.Items.Count,report.TotalPlanned);
    }
    [Theory] [InlineData("CON")] [InlineData("COM1.txt")] [InlineData("a/b")] [InlineData("x:y")] [InlineData("name.")] [InlineData("name ")] [InlineData("..")] [InlineData("LPT¹")]
    public async Task InvalidOrReservedTermFoldersDoNotCreateDestination(string term)
    {
        using var tree = new TemporaryTree(); var file=tree.File("source/item.txt"); var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"dest");
        var plan=await service.PlanAsync(Request(tree,dest,[Result(file,term)],FolderOrganization.SearchTerm,terms:[term]));
        Assert.False(plan.CanExecute); Assert.Equal(PlannedAction.Unavailable,Assert.Single(plan.Items).Action); Assert.False(Directory.Exists(dest));
    }
    [Fact] public async Task CaseNormalizedTermFolderCollisionsAreExplicit()
    {
        using var tree=new TemporaryTree(); var a=tree.File("src/a.txt"); var b=tree.File("src/b.txt"); var service=new TestTransferService();
        var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(a,"term"),Result(b,"TERM")],FolderOrganization.SearchTerm,terms:["term","TERM"]));
        Assert.Contains(plan.Items,x=>x.Action==PlannedAction.Unavailable && x.Message.Contains("collide"));
    }
    [Theory] [InlineData(ConflictPolicy.Skip)] [InlineData(ConflictPolicy.KeepBoth)] [InlineData(ConflictPolicy.Ask)] [InlineData(ConflictPolicy.Replace)]
    public async Task ExistingFilePoliciesPreserveSourceAndRequireExplicitReplacement(ConflictPolicy policy)
    {
        using var tree=new TemporaryTree(); var source=tree.File("source/product.txt","new synthetic"); var old=tree.File("dest/product.txt","old synthetic"); var extra=tree.File("source/extra.txt");
        var service=new TestTransferService(); var plan=await service.PlanAsync(Request(tree,Path.GetDirectoryName(old)!,[Result(source),Result(extra)],policy:policy));
        if(policy==ConflictPolicy.Replace) await Assert.ThrowsAsync<InvalidOperationException>(()=>service.ExecuteAsync(plan));
        var decisions=0;
        var report=await service.ExecuteAsync(plan,policy==ConflictPolicy.Replace,(c,t)=>{ decisions++; return Task.FromResult(new ConflictDecision(ConflictChoice.Replace)); });
        Assert.Equal("new synthetic",File.ReadAllText(source)); Assert.Equal(0,report.Failures);
        Assert.Equal(policy==ConflictPolicy.Ask?1:0,decisions);
        if(policy is ConflictPolicy.Skip or ConflictPolicy.KeepBoth) Assert.Equal("old synthetic",File.ReadAllText(old)); else Assert.Equal("new synthetic",File.ReadAllText(old));
        if(policy==ConflictPolicy.KeepBoth) { Assert.Equal("new synthetic",File.ReadAllText(Path.Combine(tree.Root,"dest","product (1).txt"))); Assert.Equal(1,report.Renamed); }
    }
    [Theory] [InlineData(ConflictChoice.Skip)] [InlineData(ConflictChoice.KeepBoth)] [InlineData(ConflictChoice.Replace)] [InlineData(ConflictChoice.Cancel)]
    public async Task AskSupportsEveryDecisionAndApplyToRemaining(ConflictChoice choice)
    {
        using var tree=new TemporaryTree(); var a=tree.File("src/a.txt","A new"); var b=tree.File("src/b.txt","B new"); tree.File("dest/a.txt","A old"); tree.File("dest/b.txt","B old");
        var service=new TestTransferService(); var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(a),Result(b)],policy:ConflictPolicy.Ask)); var calls=0;
        var report=await service.ExecuteAsync(plan,resolveConflict:(c,t)=>{ calls++; return Task.FromResult(new ConflictDecision(choice,true)); });
        Assert.Equal(1,calls);
        Assert.Equal(choice==ConflictChoice.Cancel?TransferStatus.Cancelled:choice==ConflictChoice.Skip?TransferStatus.CompletedWithWarnings:TransferStatus.Completed,report.Status);
        if(choice==ConflictChoice.Cancel) Assert.Equal(2,report.NotProcessed);
        Assert.Equal("A new",File.ReadAllText(a)); Assert.Equal("B new",File.ReadAllText(b));
    }
    [Theory] [InlineData(ConflictPolicy.Skip)] [InlineData(ConflictPolicy.KeepBoth)] [InlineData(ConflictPolicy.Ask)] [InlineData(ConflictPolicy.Replace)]
    public async Task ConflictsAppearingAfterPreviewAreRevalidated(ConflictPolicy policy)
    {
        using var tree=new TemporaryTree(); var source=tree.File("src/item.txt","source"); var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"dest");
        var plan=await service.PlanAsync(Request(tree,dest,[Result(source)],policy:policy)); var old=tree.File("dest/item.txt","late existing"); var calls=0;
        var report=await service.ExecuteAsync(plan,policy==ConflictPolicy.Replace,(c,t)=>{ calls++; Assert.Contains("after preview",c.Reason); return Task.FromResult(new ConflictDecision(ConflictChoice.Skip)); });
        Assert.Equal("late existing",File.ReadAllText(old)); Assert.Equal(0,report.Failures);
        Assert.Equal(policy is ConflictPolicy.Ask or ConflictPolicy.Replace?1:0,calls);
    }
    [Fact] public async Task ConflictCreatedWhileStreamingDoesNotOverwrite()
    {
        using var tree=new TemporaryTree(); var source=tree.File("src/item.bin"); using(var s=new FileStream(source,FileMode.Open,FileAccess.Write)) s.SetLength(4*1024*1024);
        var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"dest"); var plan=await service.PlanAsync(Request(tree,dest,[Result(source)])); var injected=false;
        var report=await service.ExecuteAsync(plan,progress:new InlineProgress<TransferProgress>(p=>{ if(p.CurrentBytes>0 && !injected) { injected=true; File.WriteAllText(Path.Combine(dest,"item.bin"),"appeared during copy"); } }));
        Assert.Equal("appeared during copy",File.ReadAllText(Path.Combine(dest,"item.bin"))); Assert.Equal(1,report.Skipped); Assert.Empty(Directory.GetFiles(dest,".fileforge-*.tmp"));
    }
    [Fact] public async Task DifferentSourcesWithSameNameReserveKeepBothNames()
    {
        using var tree=new TemporaryTree(); var a=tree.File("one/item.txt","A"); var b=tree.File("two/item.txt","B"); tree.File("dest/item.txt","old"); tree.File("dest/item (1).txt","old1");
        var service=new TestTransferService(); var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(a),Result(b)],policy:ConflictPolicy.KeepBoth));
        Assert.Equal(2,plan.Items.Select(x=>x.Destination).Distinct(StringComparer.OrdinalIgnoreCase).Count()); var report=await service.ExecuteAsync(plan);
        Assert.Equal(2,report.Renamed); Assert.Equal("old",File.ReadAllText(Path.Combine(tree.Root,"dest/item.txt")));
    }
    [Fact] public async Task SameSourceDestinationAndHardLinkAreRejected()
    {
        using var tree=new TemporaryTree(); var file=tree.File("source/item.txt"); var service=new TestTransferService();
        var same=await service.PlanAsync(Request(tree,Path.GetDirectoryName(file)!,[Result(file)],policy:ConflictPolicy.Replace)); Assert.False(same.CanExecute);
        var dest=tree.Folder("dest"); var linked=Path.Combine(dest,"item.txt"); Assert.True(CreateHardLinkW(linked,file,IntPtr.Zero),"Synthetic hard link creation failed.");
        var plan=await service.PlanAsync(Request(tree,dest,[Result(file)],policy:ConflictPolicy.Replace)); Assert.False(plan.CanExecute); Assert.Contains("same file",Assert.Single(plan.Items).Message);
    }
    [Fact] public async Task DestinationInsideSelectedDirectoryAndExtensionGroupingDirectoriesAreInvalid()
    {
        using var tree=new TemporaryTree(); var directory=tree.Folder("source"); tree.File("source/item.txt"); var service=new TestTransferService();
        var plan=await service.PlanAsync(Request(tree,Path.Combine(directory,"dest"),[Result(directory)])); Assert.False(plan.CanExecute); Assert.False(Directory.Exists(Path.Combine(directory,"dest")));
        var extension=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(directory)],FolderOrganization.Extension)); Assert.False(extension.CanExecute);
    }
    [Fact] public async Task TypeConflictsNeverReplaceDirectories()
    {
        using var tree=new TemporaryTree(); var file=tree.File("source/item.txt","new"); var existing=tree.File("dest/item.txt/retained.txt","retained"); var service=new TestTransferService();
        var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(file)],policy:ConflictPolicy.Ask));
        Assert.Equal(PlannedAction.Conflict,Assert.Single(plan.Items).Action); var report=await service.ExecuteAsync(plan,resolveConflict:(c,t)=>throw new Exception("Directory must never be offered replacement"));
        Assert.Equal(1,report.Skipped); Assert.Equal("retained",File.ReadAllText(existing));
    }
    [Fact] public async Task SourceRemovedOrChangedAfterPreviewCannotBeCopied()
    {
        using var tree=new TemporaryTree(); var a=tree.File("src/a.txt"); var b=tree.File("src/b.txt"); var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"dest");
        var plan=await service.PlanAsync(Request(tree,dest,[Result(a),Result(b)])); File.Delete(a); File.AppendAllText(b,"changed");
        var report=await service.ExecuteAsync(plan); Assert.Equal(2,report.Failures); Assert.Equal(TransferStatus.Failed,report.Status); Assert.False(Directory.Exists(dest));
    }
    [Fact] public async Task MetadataChangedSinceSearchAndDirectoryChangedSincePreviewAreDisclosed()
    {
        using var tree=new TemporaryTree(); var a=tree.File("src/a.txt"); var selected=Result(a); File.AppendAllText(a,"changed"); var service=new TestTransferService();
        var stale=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[selected])); Assert.False(stale.CanExecute);
        var directory=Path.GetDirectoryName(a)!; var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(directory)]));
        tree.File("src/added.txt"); Directory.SetLastWriteTimeUtc(directory,DateTime.UtcNow.AddMinutes(1));
        var report=await service.ExecuteAsync(plan); Assert.True(report.Failures>0); Assert.Equal(0,report.FilesCopied);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task CancellationCleansOnlyOwnedTemporaryAndPreservesExistingAndSource(bool replace)
    {
        using var tree=new TemporaryTree(); var source=tree.File("source/item.bin"); using(var s=new FileStream(source,FileMode.Open,FileAccess.Write)) s.SetLength(16*1024*1024);
        var dest=tree.Folder("dest"); var unrelated=tree.File("dest/.fileforge-unowned.tmp","not ours"); var old=replace?tree.File("dest/item.bin","old"):null; var before=Digest(source);
        var service=new TestTransferService(); var plan=await service.PlanAsync(Request(tree,dest,[Result(source)],policy:replace?ConflictPolicy.Replace:ConflictPolicy.Skip)); using var cancel=new CancellationTokenSource();
        var report=await service.ExecuteAsync(plan,replacementConfirmed:replace,progress:new InlineProgress<TransferProgress>(p=>{ if(p.CurrentBytes>0) cancel.Cancel(); }),cancellationToken:cancel.Token);
        Assert.Equal(TransferStatus.Cancelled,report.Status); Assert.Equal(0,report.FilesCopied); Assert.Equal(1,report.NotProcessed);
        Assert.Equal("not ours",File.ReadAllText(unrelated)); Assert.Single(Directory.GetFiles(dest,".fileforge-*.tmp")); Assert.Equal(before,Digest(source));
        if(old is not null) Assert.Equal("old",File.ReadAllText(old)); else Assert.False(File.Exists(Path.Combine(dest,"item.bin")));
    }
    [Fact] public async Task ReadFailureAndReplaceFailureLeaveExistingFileUntouched()
    {
        using var tree=new TemporaryTree(); var source=tree.File("src/item.txt","new"); var old=tree.File("dest/item.txt","old"); var service=new TestTransferService();
        var request=Request(tree,Path.GetDirectoryName(old)!,[Result(source)],policy:ConflictPolicy.Replace); var plan=await service.PlanAsync(request);
        using(var locked=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.None))
        { var report=await service.ExecuteAsync(plan,true); Assert.Equal(1,report.Failures); }
        Assert.Equal("old",File.ReadAllText(old)); Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(old)!,".fileforge-*.tmp"));
        plan=await service.PlanAsync(request);
        using(var locked=new FileStream(old,FileMode.Open,FileAccess.Read,FileShare.None))
        { var report=await service.ExecuteAsync(plan,true); Assert.Equal(1,report.Failures); }
        Assert.Equal("old",File.ReadAllText(old)); Assert.Equal("new",File.ReadAllText(source)); Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(old)!,".fileforge-*.tmp"));
    }
    [Fact] public async Task AncestorBecomingFileBlocksWritesAndPlansCannotBeForgedOrReused()
    {
        using var tree=new TemporaryTree(); var source=tree.File("src/item.txt"); var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"new/dest");
        var plan=await service.PlanAsync(Request(tree,dest,[Result(source)])); tree.File("new","retained ancestor file");
        var report=await service.ExecuteAsync(plan); Assert.Equal(1,report.Failures); Assert.Equal("retained ancestor file",File.ReadAllText(Path.Combine(tree.Root,"new")));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>service.ExecuteAsync(plan));
        var forged=new TransferPlan(tree.Root,dest,FolderOrganization.SingleFolder,ConflictPolicy.Replace,plan.Items,[],true);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>service.ExecuteAsync(forged,true));
    }
    [Fact] public async Task ConcurrentExecutorsAreRejectedAcrossServiceInstances()
    {
        using var tree=new TemporaryTree(); var source=tree.File("src/item.bin"); using(var s=new FileStream(source,FileMode.Open,FileAccess.Write)) s.SetLength(1024*1024);
        var first=new TestTransferService(); var second=new TestTransferService(); var a=await first.PlanAsync(Request(tree,Path.Combine(tree.Root,"a"),[Result(source)])); var b=await second.PlanAsync(Request(tree,Path.Combine(tree.Root,"b"),[Result(source)]));
        using var entered=new ManualResetEventSlim(); using var release=new ManualResetEventSlim(); var waited=0;
        var running=first.ExecuteAsync(a,progress:new InlineProgress<TransferProgress>(p=>{ if(Interlocked.Exchange(ref waited,1)==0) { entered.Set(); Assert.True(release.Wait(TimeSpan.FromSeconds(15),TestContext.Current.CancellationToken)); } }));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(15),TestContext.Current.CancellationToken));
        try { await Assert.ThrowsAsync<InvalidOperationException>(()=>second.ExecuteAsync(b)); } finally { release.Set(); }
        Assert.Equal(1,(await running).FilesCopied);
    }
    [Fact] public async Task LargeFileUsesByteProgressAndHashEquality()
    {
        using var tree=new TemporaryTree(); var source=tree.File("source/large.bin"); using(var s=new FileStream(source,FileMode.Open,FileAccess.Write)) s.SetLength(64L*1024*1024);
        var service=new TestTransferService(); var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[Result(source)])); long previous=0; var updates=0;
        var report=await service.ExecuteAsync(plan,progress:new InlineProgress<TransferProgress>(p=>{ Assert.True(p.BytesWritten>=previous); previous=p.BytesWritten; updates++; }));
        Assert.Equal(64L*1024*1024,report.BytesWritten); Assert.True(updates>=2); Assert.Equal(Digest(source),Digest(Path.Combine(tree.Root,"dest/large.bin")));
    }
    [Theory] [InlineData(100)] [InlineData(1000)] [InlineData(10000)]
    public async Task ControlledSmallFileScalesCopyAndHashEveryFile(int count)
    {
        using var tree=new TemporaryTree(); var items=Enumerable.Range(0,count).Select(i=>Result(tree.File($"source/{i:D5}.txt",$"Synthetic FileForge scale fixture {i:D5}"))).ToArray();
        var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"dest"); var watch=Stopwatch.StartNew(); var plan=await service.PlanAsync(Request(tree,dest,items)); var planning=watch.Elapsed.TotalMilliseconds;
        Assert.False(Directory.Exists(dest)); watch.Restart(); var report=await service.ExecuteAsync(plan); var copying=watch.Elapsed.TotalMilliseconds;
        Assert.Equal(count,report.FilesCopied); Assert.Equal(0,report.Failures); Assert.Equal(TransferStatus.Completed,report.Status);
        foreach(var item in items) Assert.Equal(Digest(item.AbsolutePath),Digest(Path.Combine(dest,item.Name)));
        var output=Environment.GetEnvironmentVariable("FILEFORGE_TRANSFER_METRICS");
        if(!string.IsNullOrWhiteSpace(output)) File.WriteAllText(output+$"-{count}.json",JsonSerializer.Serialize(new { Files=count, Bytes=report.BytesWritten, PlanningMilliseconds=planning, CopyMilliseconds=copying, HashVerified=count, report.Failures, report.Status, ParallelCopies=1 },new JsonSerializerOptions { WriteIndented=true }));
    }
    [Fact] public async Task JunctionsAndDestinationJunctionAncestorsAreRejectedWithoutTraversal()
    {
        using var tree=new TemporaryTree(); var source=tree.Folder("source"); var item=tree.File("source/item.txt","retained"); var link=Path.Combine(source,"cycle");
        var start=new ProcessStartInfo("cmd.exe") { UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,Arguments=$"/d /c mklink /J \"{link}\" \"{source}\"" };
        using var process=Process.Start(start)!; var output=await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken); var error=await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken); await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode==0,output+error);
        try
        {
            var service=new TestTransferService(); var dest=Path.Combine(tree.Root,"dest"); var plan=await service.PlanAsync(Request(tree,dest,[Result(source)]));
            Assert.Contains(plan.Items,x=>x.Source==link && x.Action==PlannedAction.Unavailable); Assert.True(plan.Items.Count<10);
            var report=await service.ExecuteAsync(plan); Assert.Equal(1,report.FilesCopied); Assert.True(report.NotProcessed>0); Assert.False(Directory.Exists(Path.Combine(dest,"source/cycle")));
            var invalid=await service.PlanAsync(Request(tree,Path.Combine(link,"uncreated"),[Result(item)])); Assert.False(invalid.CanExecute); Assert.False(Directory.Exists(Path.Combine(source,"uncreated")));
        }
        finally { Assert.Equal(source,Path.GetDirectoryName(Path.GetFullPath(link))); Directory.Delete(link); }
    }
    [Fact] public async Task ChangedReplacementDestinationRequiresRenewedDecision()
    {
        using var tree=new TemporaryTree(); var source=tree.File("src/item.txt","new"); var old=tree.File("dest/item.txt","original"); var service=new TestTransferService();
        var plan=await service.PlanAsync(Request(tree,Path.GetDirectoryName(old)!,[Result(source)],policy:ConflictPolicy.Replace)); File.WriteAllText(old,"changed after preview"); var calls=0;
        var report=await service.ExecuteAsync(plan,true,(c,t)=>{ calls++; return Task.FromResult(new ConflictDecision(ConflictChoice.Skip)); });
        Assert.Equal(1,calls); Assert.Equal(1,report.Skipped); Assert.Equal("changed after preview",File.ReadAllText(old));
    }
    [Fact] public async Task CanonicalAliasesAreDeduplicatedBeforeKeepBothAndOverlapPlanning()
    {
        using var tree=new TemporaryTree(); var source=tree.File("source/item.txt","synthetic canonical identity"); tree.Folder("source/child");
        var selected=Result(source); var alias=selected with { AbsolutePath=Path.Combine(tree.Root,"source","child","..","item.txt") };
        var service=new TestTransferService(); var plan=await service.PlanAsync(Request(tree,Path.Combine(tree.Root,"dest"),[selected,alias],policy:ConflictPolicy.KeepBoth));
        Assert.Single(plan.Items); Assert.Contains(plan.Warnings,x=>x.Contains("canonical path identity"));
        var report=await service.ExecuteAsync(plan); Assert.Equal(1,report.FilesCopied); Assert.Equal(0,report.Renamed); Assert.Equal(1,report.TotalPlanned);
        Assert.Equal(Digest(source),Digest(Path.Combine(tree.Root,"dest/item.txt")));
    }
    // Apply xUnit's run cancellation by default while retaining explicit operation-cancellation tests.
    private sealed class TestTransferService
    {
        private readonly FileTransferService service = new();
        public Task<TransferPlan> PlanAsync(TransferRequest request) => service.PlanAsync(request,TestContext.Current.CancellationToken);
        public Task<TransferReport> ExecuteAsync(TransferPlan plan,bool replacementConfirmed=false,ConflictResolver? resolveConflict=null,IProgress<TransferProgress>? progress=null)
            => service.ExecuteAsync(plan,replacementConfirmed,resolveConflict,progress,TestContext.Current.CancellationToken);
        public Task<TransferReport> ExecuteAsync(TransferPlan plan,CancellationToken cancellationToken,bool replacementConfirmed=false,ConflictResolver? resolveConflict=null,IProgress<TransferProgress>? progress=null)
            => service.ExecuteAsync(plan,replacementConfirmed,resolveConflict,progress,cancellationToken);
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool CreateHardLinkW(string newName,string existing,IntPtr security);
}