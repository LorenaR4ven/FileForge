namespace FileForge.Core.Models;

public enum MatchMode { Contains, Exact, StartsWith, EndsWith, ProductCode, Wildcard, Regex }
[Flags]
public enum ResultTypes { Files = 1, Directories = 2, Both = Files | Directories }
public enum EntryType { File, Directory }
public enum SearchStatus { Completed, CompletedWithErrors, Cancelled, InvalidRequest }
public enum InputStatus { Valid, Empty, Duplicate, Invalid }
public enum TermStatus { SingleMatch, MultipleMatches, NotFound, Unresolved, FilteredOut }

public sealed record SearchOptions
{
    public MatchMode Mode { get; init; } = MatchMode.Contains;
    public ResultTypes ResultTypes { get; init; } = ResultTypes.Files;
    public bool Recursive { get; init; } = true;
    public bool CaseSensitive { get; init; }
    public bool NormalizeAccents { get; init; } = true;
    public bool IncludeHidden { get; init; }
    public bool ExactIncludesExtension { get; init; }
    public IReadOnlyList<string> Extensions { get; init; } = Array.Empty<string>();
    public bool ExtractProductCodePrefix { get; init; }
    public IReadOnlyList<string> ExcludedExtensions { get; init; } = Array.Empty<string>();
    public string NameContains { get; init; } = "";
    public IReadOnlyList<string> NameExcludes { get; init; } = Array.Empty<string>();
    public bool ExcludeParentheses { get; init; }
    public IReadOnlyList<string> ExcludePatterns { get; init; } = Array.Empty<string>();
    public MatchMode ExcludePatternMode { get; init; } = MatchMode.Contains;
    public TimeSpan RegexTimeout { get; init; } = TimeSpan.FromMilliseconds(100);
    public TimeSpan ProgressInterval { get; init; } = TimeSpan.FromMilliseconds(100);
}

public sealed record SearchRequest(string SourcePath, IReadOnlyList<string?> Terms, SearchOptions Options)
{
    public static SearchRequest Single(string sourcePath, string term, SearchOptions? options = null) =>
        new(sourcePath, new[] { term }, options ?? new());

    public static SearchRequest Bulk(string sourcePath, string text, SearchOptions? options = null) =>
        new(sourcePath, Validation.TermInput.Split(text), options ?? new());
}
