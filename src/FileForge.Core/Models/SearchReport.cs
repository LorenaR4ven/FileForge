namespace FileForge.Core.Models;

public sealed record InputEntry(int Index, string? Original, string Value, InputStatus Status, int? DuplicateOf = null);
public sealed record TermOutcome(string Term, int MatchCount, TermStatus Status);
public sealed record SearchExclusion(string Path,string Reason,IReadOnlyList<string> Terms);
public sealed record SearchError(string Path, string Code, string Message, string? Term = null);
public sealed record SearchResult(
    string Name, string AbsolutePath, string RelativePath, string Extension, EntryType Type,
    long? Size, DateTimeOffset? LastModifiedUtc, IReadOnlyList<string> MatchedTerms);
public sealed record SearchProgress(long InspectedElements, int UniqueResults, int Errors, TimeSpan Elapsed);

public sealed record SearchSummary(
    int ReceivedTerms, int UniqueValidTerms, int DuplicateEntries, int EmptyEntries, int InvalidEntries,
    int FoundTerms, int NotFoundTerms, int UnresolvedTerms, int MultipleMatchTerms,
    int UniqueFiles, int UniqueDirectories, long InspectedElements, int Errors,
    TimeSpan Duration, SearchStatus Status);

public sealed record SearchReport(
    SearchSummary Summary, IReadOnlyList<InputEntry> Inputs, IReadOnlyList<TermOutcome> Terms,
    IReadOnlyList<SearchResult> Results, IReadOnlyList<SearchError> Errors)
{
    public IReadOnlyList<SearchExclusion> Exclusions {get;init;}=Array.Empty<SearchExclusion>();
    public int FilteredOutCount { get; init; }
    public IReadOnlyList<TermOutcome> FilteredTerms { get; init; } = Array.Empty<TermOutcome>();
    public IEnumerable<SearchResult> UniqueFiles => Results.Where(x => x.Type == EntryType.File);
    public IEnumerable<SearchResult> UniqueDirectories => Results.Where(x => x.Type == EntryType.Directory);
}
