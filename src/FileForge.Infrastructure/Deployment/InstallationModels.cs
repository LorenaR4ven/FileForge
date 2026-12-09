using System.Security.Cryptography;
using System.Text.Json;

namespace FileForge.Infrastructure.Deployment;

public static class ProductIdentity
{
    public const string Id = "FileForge.714b3d10-c191-4149-a821-f1dd3f550cb8";
    public const string ManifestName = ".fileforge-install.json";
    public const string PayloadName = "fileforge-payload.json";
    public const string Executable = "FileForge.Desktop.exe";
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
}
public sealed record PayloadFile(string Path, string Sha256);
public sealed record PayloadManifest(string ProductId, string Version, IReadOnlyList<PayloadFile> Files);
public sealed record OwnedFile(string Path, string Sha256);
public sealed record InstallOptions(bool Explorer = true, bool StartMenu = true, bool Desktop = false);
public sealed record InstalledState(string ProductId, string Version, string Location, InstallOptions Options,
    IReadOnlyList<OwnedFile> Files, IReadOnlyList<string> CreatedDirectories);
public sealed record ExistingInstallation(string Version, string Location);
public sealed record InstallRequest(string Payload, string Target, string Uninstaller, string StartShortcut, string DesktopShortcut, InstallOptions Options);
public sealed record SetupResult(bool Success, IReadOnlyList<string> Warnings);
public interface IInstallationRegistry
{
    ExistingInstallation? Find();
    object Capture(string target);
    void Apply(InstalledState state);
    void Remove(InstalledState state);
    void Restore(object snapshot);
}
public interface IInstalledProcessProbe { bool IsRunning(string executable); }
public sealed class ApplicationRunningException() : IOException("Close the installed FileForge window and retry. No process was terminated.");
public sealed record InstallationEnvironment(string StartShortcut, string DesktopShortcut, IReadOnlyList<string> ProtectedRoots, IReadOnlyList<string> ForbiddenTrees)
{
    public static InstallationEnvironment CurrentUser() => new(
        System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Programs), "FileForge", "FileForge.lnk"),
        System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "FileForge.lnk"),
        new[] { System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), System.Environment.GetFolderPath(System.Environment.SpecialFolder.Programs) },
        new[] { System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows), System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles), System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFilesX86) });
}
public static class InstallationPaths
{
    public static bool Same(string a, string b) => StringComparer.OrdinalIgnoreCase.Equals(a, b);
    public static bool Within(string path, string root) => Same(path, root) || path.StartsWith(System.IO.Path.TrimEndingDirectorySeparator(root) + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    public static string Full(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !System.IO.Path.IsPathFullyQualified(path) || path.IndexOfAny(['\0','"','\r','\n']) >= 0 || path.StartsWith(@"\\?\",StringComparison.Ordinal) || path.StartsWith(@"\\.\",StringComparison.Ordinal)) throw new IOException("Use a normal absolute installation path.");
        var literalRoot=System.IO.Path.GetPathRoot(path)!;
        foreach(var component in path[literalRoot.Length..].Split(System.IO.Path.DirectorySeparatorChar,System.IO.Path.AltDirectorySeparatorChar))
            if(component.Length>0 && component is not ("." or "..") && (component.EndsWith(' ') || component.EndsWith('.'))) throw new IOException("Trailing dots/spaces are not accepted in installation paths.");
        var full=System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(path));
        var root=System.IO.Path.GetPathRoot(full)!;
        foreach(var component in full[root.Length..].Split(System.IO.Path.DirectorySeparatorChar,System.IO.Path.AltDirectorySeparatorChar))
        {
            if(component.Length==0)continue;
            if(component.EndsWith(' ') || component.EndsWith('.') || component.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())>=0 || System.Text.RegularExpressions.Regex.IsMatch(component.Split('.')[0],@"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[1-9¹²³]|LPT[1-9¹²³])$",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant))throw new IOException("Invalid/reserved Windows installation path component.");
        }
        return full;
    }
    public static string Child(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || System.IO.Path.IsPathRooted(relative) || relative.Split('/','\\').Any(x=>x is ".." or "." or "")) throw new IOException("Invalid package relative path.");
        var full=Full(System.IO.Path.Combine(root,relative));
        if (!Within(full,root) || Same(full,root)) throw new IOException("Package path escapes its installation directory.");
        return full;
    }
    public static void CheckAncestors(string path, bool protectRepository = true)
    {
        for(string? current=path;current is not null;current=System.IO.Path.GetDirectoryName(current))
        {
            if (File.Exists(current) || Directory.Exists(current))
            {
                var attr=File.GetAttributes(current);
                if ((attr & (FileAttributes.ReparsePoint | FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000))!=0) throw new IOException("Installation paths cannot traverse reparse/offline/recall entries.");
                if (protectRepository && (Directory.Exists(System.IO.Path.Combine(current,".git")) || File.Exists(System.IO.Path.Combine(current,".git")))) throw new IOException("The development repository must not be an installation/uninstallation target.");
            }
        }
    }
    public static string Hash(string path) { using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read); return Convert.ToHexString(SHA256.HashData(input)); }
}