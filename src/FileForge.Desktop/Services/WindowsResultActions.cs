using System.Diagnostics;
using System.Runtime.InteropServices;
using FileForge.Core.Models;

namespace FileForge.Desktop.Services;

/// <summary>Explicit user actions only. Does not participate in directory searches.</summary>
public sealed class WindowsResultActions : IResultActions
{
    public void Open(SearchResult result) => Process.Start(new ProcessStartInfo(result.AbsolutePath) { UseShellExecute = true });
    public void Reveal(SearchResult result)
    {
        var start = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
        start.Arguments = "/select,\"" + result.AbsolutePath.Replace("\"", "") + "\"";
        Process.Start(start);
    }
    public void CopyText(string text) => System.Windows.Clipboard.SetText(text);
    public void ShowProperties(SearchResult result)
    {
        var info = new ShellExecuteInfo
        {
            Size = Marshal.SizeOf<ShellExecuteInfo>(), Mask = 0x0000000C, Verb = "properties",
            File = result.AbsolutePath, Show = 1
        };
        if (!ShellExecuteEx(ref info)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellExecuteInfo
    {
        public int Size; public uint Mask; public IntPtr Window;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Verb;
        [MarshalAs(UnmanagedType.LPWStr)] public string? File;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Parameters;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Directory;
        public int Show; public IntPtr Instance; public IntPtr IdList;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Class;
        public IntPtr ClassKey; public uint HotKey; public IntPtr Icon; public IntPtr Process;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShellExecuteEx(ref ShellExecuteInfo info);
}
