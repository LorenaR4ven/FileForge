using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using FileForge.Core.Models;
using FileForge.Infrastructure.IO;
namespace FileForge.Desktop.Services;
/// <summary>Two decoders, bounded frozen-image LRU. No content access for remote/unknown/cloud storage.</summary>
public sealed class ThumbnailService
{
    public static ThumbnailService Shared {get;}=new();
    private readonly Func<SearchResult,CancellationToken,BitmapSource?> loader;
    public ThumbnailService():this(Load){}
    internal ThumbnailService(Func<SearchResult,CancellationToken,BitmapSource?> loader)=>this.loader=loader;
    private readonly SemaphoreSlim workers=new(2,2);
    private readonly object gate=new();
    private readonly Dictionary<string,LinkedListNode<(string Key,BitmapSource Image)>> cache=new(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<(string Key,BitmapSource Image)> lru=new();
    public const int MaximumEntries=512; // at most 512 * 64 * 64 * 4 = 8 MiB decoded pixels
    public int CachedEntries {get{lock(gate)return cache.Count;}}
    public async Task<BitmapSource?> GetAsync(SearchResult result,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(result.Type!=EntryType.File)return null;
        var key=result.AbsolutePath+"|"+result.Size+"|"+result.LastModifiedUtc?.Ticks;
        lock(gate){if(cache.TryGetValue(key,out var node)){lru.Remove(node);lru.AddFirst(node);return node.Value.Image;}}
        await workers.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var image=await Task.Run(()=>loader(result,token),token).ConfigureAwait(false);token.ThrowIfCancellationRequested();
            if(image is not null)image=Remember(key,image);return image;
        }
        finally{workers.Release();}
    }
    internal BitmapSource Remember(string key,BitmapSource image)
    {
        if(image.Format!=System.Windows.Media.PixelFormats.Pbgra32){var converted=new FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Pbgra32,null,0);converted.Freeze();image=converted;}
        if(!image.IsFrozen||image.PixelWidth>64||image.PixelHeight>64)throw new ArgumentException("Cache accepts frozen reduced images only.");
        lock(gate){if(cache.TryGetValue(key,out var existing))return existing.Value.Image;var node=lru.AddFirst((key,image));cache.Add(key,node);while(cache.Count>MaximumEntries){var last=lru.Last!;cache.Remove(last.Value.Key);lru.RemoveLast();}return image;}
    }
    private static BitmapSource? Load(SearchResult result,CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();var attr=File.GetAttributes(result.AbsolutePath);
            var classification=ProviderEntries.Inspect(result.AbsolutePath,attr);
            if(classification is EntryAvailability.UnsafeLink or EntryAvailability.UnknownReparse)return null;
            var local=classification==EntryAvailability.Local&&!attr.HasFlag(FileAttributes.ReparsePoint)&&IsLocalStorage(result.AbsolutePath);
            // Shell cache lookup never extracts a thumbnail or requests file content.
            if(!local)return CachedShell(result.AbsolutePath);
            if(!new[]{".png",".jpg",".jpeg",".bmp",".gif",".tif",".tiff",".webp"}.Contains(result.Extension,StringComparer.OrdinalIgnoreCase))return CachedShell(result.AbsolutePath);
            if(result.Size is > 536870912)return CachedShell(result.AbsolutePath);
            // Check ancestors too: a local-looking file inside a cloud/junction directory must not hydrate via preview.
            for(var parent=Path.GetDirectoryName(result.AbsolutePath);parent is not null;parent=Path.GetDirectoryName(parent))
            {
                var a=File.GetAttributes(parent);if(a.HasFlag(FileAttributes.ReparsePoint)||((int)a&(0x1000|0x40000|0x400000))!=0)return CachedShell(result.AbsolutePath);
            }
            using var stream=new FileStream(result.AbsolutePath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            var frame=decoder.Frames[0];var scale=Math.Min(1d,64d/Math.Max(frame.PixelWidth,frame.PixelHeight));
            token.ThrowIfCancellationRequested();stream.Position=0;
            var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=Math.Max(1,(int)(frame.PixelWidth*scale));bitmap.DecodePixelHeight=Math.Max(1,(int)(frame.PixelHeight*scale));bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();return bitmap;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Runtime.InteropServices.COMException or System.IO.FileFormatException or System.Security.SecurityException){return null;}
    }
    private static bool IsLocalStorage(string path)
    {
        var drive=new DriveInfo(Path.GetPathRoot(path)!);
        if(drive.DriveType!=DriveType.Fixed)return false;
        var root=Path.GetPathRoot(path)!;
        if(root.Length<2||root[1]!=':')return false;
        var target=new System.Text.StringBuilder(1024);
        return QueryDosDeviceW(root[..2],target,target.Capacity)>0&&target.ToString().StartsWith(@"\Device\HarddiskVolume",StringComparison.OrdinalIgnoreCase);
    }
    private static BitmapSource? CachedShell(string path)
    {
        object? factory=null;IntPtr bitmap=IntPtr.Zero;
        try
        {
            var id=typeof(IShellItemImageFactory).GUID;
            if(SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out factory)!=0)return null;
            if(((IShellItemImageFactory)factory).GetImage(new NativeSize{Width=64,Height=64},0x18,out bitmap)!=0||bitmap==IntPtr.Zero)return null;
            var image=Imaging.CreateBitmapSourceFromHBitmap(bitmap,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            if(image.PixelWidth>64||image.PixelHeight>64)return null;image.Freeze();return image;
        }
        finally{if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);if(factory is not null&&Marshal.IsComObject(factory))Marshal.FinalReleaseComObject(factory);}
    }
    [StructLayout(LayoutKind.Sequential)]private struct NativeSize{public int Width,Height;}
    [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]private interface IShellItemImageFactory{[PreserveSig]int GetImage(NativeSize size,uint flags,out IntPtr bitmap);}
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=true)]private static extern int SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out object item);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern uint QueryDosDeviceW(string name,System.Text.StringBuilder target,int count);
    [DllImport("gdi32.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool DeleteObject(IntPtr value);
}
