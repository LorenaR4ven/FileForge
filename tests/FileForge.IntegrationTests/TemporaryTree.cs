namespace FileForge.IntegrationTests;

internal sealed class TemporaryTree : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "FileForge-tests-" + Guid.NewGuid().ToString("N"));
    public TemporaryTree() => Directory.CreateDirectory(Root);
    public string Folder(string relative)
    {
        var path = Path.Combine(Root, relative);
        Directory.CreateDirectory(path);
        return path;
    }
    public string File(string relative, string content = "synthetic")
    {
        var path = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
        return path;
    }
    public void Dispose()
    {
        // Only delete this fixture's checked, absolute synthetic root.
        var full = Path.GetFullPath(Root);
        var parent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        if (Path.GetDirectoryName(full) != parent || !Path.GetFileName(full).StartsWith("FileForge-tests-", StringComparison.Ordinal))
            throw new InvalidOperationException("Unexpected fixture cleanup path.");
        Directory.Delete(full, true);
    }
}

internal sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
{
    public void Report(T value) => report(value);
}
