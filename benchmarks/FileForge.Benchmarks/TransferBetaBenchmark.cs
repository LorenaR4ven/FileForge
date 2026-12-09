using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using FileForge.Core.Models;
using FileForge.Core.Transfers;
using FileForge.Infrastructure.Transfers;
internal static class TransferBetaBenchmark
{
    public static async Task<int> Run(string[] args)
    {
        System.Runtime.Loader.AssemblyLoadContext? baselineContext=null;Type? baselineType=null;
        if(args.Length>2){baselineContext=new System.Runtime.Loader.AssemblyLoadContext("FileForge previous preview",true);baselineContext.Resolving+=(_,name)=>name.Name=="FileForge.Core"?typeof(SearchResult).Assembly:null;baselineType=baselineContext.LoadFromAssemblyPath(Path.GetFullPath(args[2])).GetType("FileForge.Infrastructure.Transfers.FileTransferService",true);}
        var root=Path.GetFullPath(args[1]);
        var marker=Path.Combine(root,".fileforge-synthetic-benchmark");
        if(Directory.Exists(root)&&Directory.EnumerateFileSystemEntries(root).Any()&&!File.Exists(marker))throw new IOException("Refusing an unowned benchmark root. Choose a new empty directory.");
        Directory.CreateDirectory(root);File.WriteAllText(marker,"FileForge synthetic beta benchmark v1"); var output=new List<object>();
        var buffer=new byte[1024*1024]; new Random(714).NextBytes(buffer);
        foreach(var (name,count,size,extension) in new[]{("small",500,256,"txt"),("large",2,67108864,"bin"),("images",20,524288,"bmp"),("design",8,8388608,"psd")})
        {
            var source=Path.Combine(root,name,"source");var destination=Path.Combine(root,name,"destination");Directory.CreateDirectory(source);Directory.CreateDirectory(destination);
            for(var i=0;i<count;i++){var path=Path.Combine(source,$"1271 A - Synthetic {i:D4}.{extension}");if(!File.Exists(path)){using var f=File.Create(path);for(var left=size;left>0;left-=Math.Min(left,buffer.Length))f.Write(buffer,0,Math.Min(left,buffer.Length));}}
            if(extension=="bmp")foreach(var file in Directory.GetFiles(source))
            {
                using var image=new FileStream(file,FileMode.Open,FileAccess.Write);using var header=new BinaryWriter(image);
                header.Write((ushort)0x4D42);header.Write(size);header.Write(0);header.Write(54);header.Write(40);header.Write(512);header.Write(341);header.Write((ushort)1);header.Write((ushort)24);header.Write(0);header.Write(1536*341);header.Write(2835);header.Write(2835);header.Write(0);header.Write(0);
            }
            var selection=Directory.GetFiles(source).Order().Select(p=>{var f=new FileInfo(p);return new SearchResult(f.Name,p,f.Name,f.Extension,EntryType.File,f.Length,f.LastWriteTimeUtc,new[]{"1271"});}).ToArray();
            for(var iteration=0;iteration<3;iteration++)
            foreach(var strategy in (baselineType is null?new[]{"corrected"}:iteration%2==0?new[]{"previous preview","corrected"}:new[]{"corrected","previous preview"}))
            {
                foreach(var f in Directory.GetFiles(destination))File.Delete(f);
                object service=strategy=="previous preview"?Activator.CreateInstance(baselineType!)!:new FileTransferService();var planner=(ITransferPlanner)service;var executor=(ITransferExecutor)service;var clock=Stopwatch.StartNew();
                var plan=await planner.PlanAsync(new(source,selection,new[]{"1271"},destination,FolderOrganization.SingleFolder,ConflictPolicy.Skip));var planMs=clock.Elapsed.TotalMilliseconds;clock.Restart();
                var report=await executor.ExecuteAsync(plan);var copyMs=clock.Elapsed.TotalMilliseconds;
                var valid=report.FilesCopied==count&&selection.All(f=>SHA256.HashData(File.ReadAllBytes(f.AbsolutePath)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(Path.Combine(destination,f.Name)))));
                output.Add(new{Dataset=name,Strategy=strategy,Iteration=iteration,Cache="warm; generation/readback, no cache eviction",Files=count,Bytes=(long)count*size,PlanningMs=planMs,TransferMs=copyMs,MiBPerSecond=(long)count*size/1048576d/(copyMs/1000),IntegrityPassed=valid,PlanningStages=(service as FileTransferService)?.LastPlanningTimings,ExecutionStages=(service as FileTransferService)?.LastExecutionTimings});if(!valid)throw new IOException("Benchmark integrity failed.");
            }
            foreach(var f in Directory.GetFiles(destination))File.Delete(f);var control=Stopwatch.StartNew();foreach(var f in selection)File.Copy(f.AbsolutePath,Path.Combine(destination,f.Name),false);
            output.Add(new{Dataset=name,Strategy="File.Copy sequential; no planner, durable flush, progress or mid-file cancellation",Files=count,Milliseconds=control.Elapsed.TotalMilliseconds});
            foreach(var strategy in new[]{"Windows CopyFileEx sequential","File.Copy parallel=2"})
            {
                foreach(var f in Directory.GetFiles(destination))File.Delete(f);control.Restart();
                if(strategy.StartsWith("Windows",StringComparison.Ordinal))foreach(var file in selection){var cancel=0;if(!CopyFileExW(file.AbsolutePath,Path.Combine(destination,file.Name),IntPtr.Zero,IntPtr.Zero,ref cancel,1))throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());}
                else await Parallel.ForEachAsync(selection,new ParallelOptions{MaxDegreeOfParallelism=2},(file,_)=>{File.Copy(file.AbsolutePath,Path.Combine(destination,file.Name),false);return ValueTask.CompletedTask;});
                var elapsed=control.Elapsed.TotalMilliseconds;
                var valid=selection.All(f=>SHA256.HashData(File.ReadAllBytes(f.AbsolutePath)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(Path.Combine(destination,f.Name)))));
                output.Add(new{Dataset=name,Strategy=strategy+" control; no planner/durable flush/transactional publication",Files=count,Milliseconds=elapsed,IntegrityPassed=valid});if(!valid)throw new IOException("Control integrity failed.");
            }
        }
        var directorySource=Path.Combine(root,"small","source");var directoryService=new FileTransferService();
        var directoryItem=new SearchResult("source",directorySource,"","",EntryType.Directory,null,Directory.GetLastWriteTimeUtc(directorySource),new[]{"1271"});
        var directoryPlan=await directoryService.PlanAsync(new(directorySource,new[]{directoryItem},new[]{"1271"},Path.Combine(root,"directory-plan-only"),FolderOrganization.SingleFolder,ConflictPolicy.Skip));
        output.Add(new{Dataset="Directory planning only; no execution",Entries=directoryPlan.Items.Count,PlanningStages=directoryService.LastPlanningTimings});
        baselineContext?.Unload();
        Console.WriteLine(JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));return 0;
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)][return:System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]private static extern bool CopyFileExW(string source,string target,IntPtr progress,IntPtr data,ref int cancel,uint flags);
}
