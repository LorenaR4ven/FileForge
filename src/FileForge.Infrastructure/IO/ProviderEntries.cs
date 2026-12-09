using System.ComponentModel;
using System.Runtime.InteropServices;
namespace FileForge.Infrastructure.IO;
public enum EntryAvailability { Local, OnDemand, CloudDirectory, UnsafeLink, UnknownReparse }
/// <summary>Metadata-only classification. Cloud tags are not name surrogates; unknown redirects fail closed.</summary>
public static class ProviderEntries
{
    public static bool IsCloudTag(uint tag)=>(tag & 0xFFFF0FFFu)==0x9000001Au || tag==0x80000021u;
    public static EntryAvailability Classify(FileAttributes attributes,uint tag=0)
    {
        if(attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            if((tag&0x20000000u)!=0)return EntryAvailability.UnsafeLink;
            if(!IsCloudTag(tag))return EntryAvailability.UnknownReparse;
            if(attributes.HasFlag(FileAttributes.Directory))return EntryAvailability.CloudDirectory;
        }
        return ((int)attributes & (0x1000|0x40000|0x400000))!=0?EntryAvailability.OnDemand:EntryAvailability.Local;
    }
    public static EntryAvailability Inspect(string path,FileAttributes attributes)=>Classify(attributes,attributes.HasFlag(FileAttributes.ReparsePoint)?Tag(path):0);
    public static void RequireSafe(string path,FileAttributes attributes,bool allowOnDemand)
    {
        var state=Inspect(path,attributes);
        if(state is EntryAvailability.UnsafeLink or EntryAvailability.UnknownReparse)throw new IOException("Skipped unsafe or unrecognized reparse entry: "+path);
        if(!allowOnDemand&&state==EntryAvailability.OnDemand)throw new IOException("Destination is unavailable/offline: "+path);
    }
    private static uint Tag(string path)
    {
        if(!OperatingSystem.IsWindows())return 0;
        var handle=FindFirstFileW(Path.TrimEndingDirectorySeparator(path),out var data);
        if(handle==new IntPtr(-1))throw new IOException("Cannot inspect provider tag: "+path,new Win32Exception(Marshal.GetLastWin32Error()));
        try{return data.Tag;}finally{FindClose(handle);}
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] private struct FindData
    {
        public uint Attributes;public System.Runtime.InteropServices.ComTypes.FILETIME Creation,Access,Write;
        public uint SizeHigh,SizeLow,Tag,Reserved;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=14)]public string Alternate;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern IntPtr FindFirstFileW(string path,out FindData data);
    [DllImport("kernel32.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool FindClose(IntPtr handle);
}
