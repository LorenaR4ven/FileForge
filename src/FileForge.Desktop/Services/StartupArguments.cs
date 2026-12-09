namespace FileForge.Desktop.Services;

public sealed record StartupRequest(string? Source, string? Error);
public static class StartupArguments
{
    public static StartupRequest Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0) return new(null, null);
        if (args.Count != 2 || args[0] != "--source") return new(null, "Invalid launch arguments. Use --source followed by one absolute folder path. No search was started.");
        try
        {
            var source = args[1];
            if (string.IsNullOrWhiteSpace(source) || !Path.IsPathFullyQualified(source) || source.IndexOfAny(['\0', '"', '\r', '\n']) >= 0 || source.StartsWith(@"\\.\", StringComparison.Ordinal) || source.StartsWith(@"\\?\", StringComparison.Ordinal))
                return new(null, "The launch source must be an absolute local or UNC folder path. Choose another search location.");
            return new(Path.GetFullPath(source), null);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        { return new(null, "Invalid launch source: " + ex.Message); }
    }
}