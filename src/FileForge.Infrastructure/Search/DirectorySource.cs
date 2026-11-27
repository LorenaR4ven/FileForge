namespace FileForge.Infrastructure.Search;

// Small internal seam for deterministic enumeration failures; no filesystem abstraction in Core.
internal interface IDirectorySource
{
    FileAttributes GetRootAttributes(string path);
    IEnumerable<FileSystemInfo> Enumerate(string path);
}

internal sealed class DirectorySource : IDirectorySource
{
    public FileAttributes GetRootAttributes(string path) => File.GetAttributes(path);

    public IEnumerable<FileSystemInfo> Enumerate(string path) =>
        new DirectoryInfo(path).EnumerateFileSystemInfos("*", new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = false,
            AttributesToSkip = 0,
            ReturnSpecialDirectories = false
        });
}
