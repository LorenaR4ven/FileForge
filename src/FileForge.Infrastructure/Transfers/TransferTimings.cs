using System.Diagnostics;
namespace FileForge.Infrastructure.Transfers;
internal sealed class TransferTimings
{
    private readonly Dictionary<string,double> times=new();
    public long Start()=>Stopwatch.GetTimestamp();
    public void End(string stage,long start)=>times[stage]=times.GetValueOrDefault(stage)+Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    public IDisposable Measure(string stage)=>new Scope(this,stage);
    public IReadOnlyDictionary<string,double> Snapshot()=>new System.Collections.ObjectModel.ReadOnlyDictionary<string,double>(new Dictionary<string,double>(times));
    private sealed class Scope(TransferTimings owner,string stage):IDisposable {private readonly long start=Stopwatch.GetTimestamp();public void Dispose()=>owner.End(stage,start);}
}
