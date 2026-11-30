using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using FileForge.Core.Transfers;

namespace FileForge.Infrastructure.Transfers;

internal static class TransferPaths
{
    internal static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;
    internal static string Full(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal))
            throw new IOException("Use an absolute local or UNC path, without a device prefix.");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var root = Path.GetPathRoot(full)!;
        foreach (var part in full[root.Length..].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            if (part.Length > 0) Component(part);
        return full;
    }
    internal static void Component(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or ".." || value.EndsWith(' ') || value.EndsWith('.') || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new IOException($"Invalid Windows folder/file name: {value}");
        var stem = value.Split('.')[0].TrimEnd(' ');
        if (System.Text.RegularExpressions.Regex.IsMatch(stem, @"^(CON|PRN|AUX|NUL|CLOCK\$|CONIN\$|CONOUT\$|COM[1-9¹²³]|LPT[1-9¹²³])$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new IOException($"Reserved Windows name: {value}");
    }
    internal static bool Same(string a, string b) => Comparer.Equals(a, b);
    internal static bool Inside(string candidate, string root) => Same(candidate, root) || candidate.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    internal static string Contained(string root, string relative)
    {
        if (Path.IsPathRooted(relative)) throw new IOException("A planned relative path is rooted.");
        var full = Full(Path.Combine(root, relative));
        if (!Inside(full, root)) throw new IOException("Planned path escapes the authorized destination.");
        return full;
    }
    internal static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
    internal static void SafeAttributes(FileAttributes value)
    {
        const FileAttributes unsupported = FileAttributes.ReparsePoint | FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;
        if ((value & unsupported) != 0) throw new IOException("Reparse, offline or recall-on-access entries are not supported for copying; validate the provider separately.");
    }
    internal static void CheckAncestors(string path, bool allowMissing)
    {
        string? current = path;
        while (current is not null)
        {
            var attributes = Attributes(current);
            if (attributes is null) { if (!allowMissing) throw new FileNotFoundException("Source no longer exists.", current); }
            else { SafeAttributes(attributes.Value); if (!Same(path, current) && !attributes.Value.HasFlag(FileAttributes.Directory)) throw new IOException("A path ancestor is a file."); }
            current = Path.GetDirectoryName(current);
        }
    }
    internal static FileStamp Stamp(string path) { var info = new FileInfo(path); return new(info.Length, info.LastWriteTimeUtc); }
    internal static bool SamePhysicalFile(string left, string right)
    {
        if (Same(left, right)) return true;
        if (!OperatingSystem.IsWindows()) return false;
        using var a = CreateFileW(left, 0, 7, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
        using var b = CreateFileW(right, 0, 7, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
        return !a.IsInvalid && !b.IsInvalid && GetFileInformationByHandle(a, out var x) && GetFileInformationByHandle(b, out var y)
            && (x.IndexHigh != 0 || x.IndexLow != 0) && x.Volume == y.Volume && x.IndexHigh == y.IndexHigh && x.IndexLow == y.IndexLow;
    }
    internal static string Unique(string desired, ISet<string> reserved)
    {
        var directory = Path.GetDirectoryName(desired)!; var extension = Path.GetExtension(desired); var name = Path.GetFileNameWithoutExtension(desired);
        for (var i = 1; i < 100000; i++)
        {
            var candidate = Path.Combine(directory, $"{name} ({i}){extension}");
            if (!reserved.Contains(candidate) && Attributes(candidate) is null) return candidate;
        }
        throw new IOException("No available Keep both name.");
    }
    [StructLayout(LayoutKind.Sequential)] private struct HandleInfo
    {
        public uint Attributes; public System.Runtime.InteropServices.ComTypes.FILETIME Creation, Access, Write;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out HandleInfo info);
}