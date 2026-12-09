using FileForge.Core.Models;
namespace FileForge.Core.Matching;
/// <summary>Shared pre-search and visual name/extension predicates. Does not access the filesystem.</summary>
public sealed class NameFilter
{
    private readonly SearchOptions options;
    private readonly HashSet<string> included, excluded;
    private readonly NameMatcher? contains;
    private readonly NameMatcher[] negatives;
    public NameFilter(SearchOptions options)
    {
        this.options=options;
        included=Extensions(options.Extensions);excluded=Extensions(options.ExcludedExtensions);
        contains=string.IsNullOrWhiteSpace(options.NameContains)?null:new(options.NameContains,options with{Mode=MatchMode.Contains});
        negatives=options.NameExcludes.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>new NameMatcher(x.Trim(),options with{Mode=MatchMode.Contains}))
            .Concat(options.ExcludePatterns.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>new NameMatcher(x,options with{Mode=options.ExcludePatternMode}))).ToArray();
    }
    private static HashSet<string> Extensions(IEnumerable<string> values)=>values.Select(x=>"."+x.Trim().TrimStart('.')).ToHashSet(StringComparer.OrdinalIgnoreCase);
    public bool Allows(string name,string extension,EntryType type)=>ExclusionReason(name,extension,type) is null;
    public string? ExclusionReason(string name,string extension,EntryType type)
    {
        if(type==EntryType.File && (excluded.Contains(extension)||included.Count>0&&!included.Contains(extension)))return "Extension include/exclude filter";
        if(type==EntryType.File&&options.ExcludeParentheses&&ContainsParenthesizedText(name))return "Parenthesized filename";
        if(contains is not null&&!contains.IsMatch(name,type))return "Name contains filter";
        if(negatives.Any(x=>x.IsMatch(name,type)))return "Negative name term/pattern";
        return null;
    }
    public static bool ContainsParenthesizedText(string name)
    {
        var open=name.IndexOf('(');return open>=0&&name.IndexOf(')',open+1)>=0;
    }
}
