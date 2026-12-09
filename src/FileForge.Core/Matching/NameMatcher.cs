using System.Text.RegularExpressions;
using FileForge.Core.Models;

namespace FileForge.Core.Matching;

/// <summary>A prepared term; normalize each candidate once before calling IsMatchNormalized.</summary>
public sealed class NameMatcher
{
    private readonly SearchOptions options;
    private readonly string pattern;
    private readonly Regex? regex;
    private readonly StringComparison comparison;
    public string Term { get; }

    public NameMatcher(string term, SearchOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(term);
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
        Term = term;
        pattern = TextNormalizer.Normalize(term, options.NormalizeAccents);
        if(options.Mode==MatchMode.ProductCode && options.ExtractProductCodePrefix)
        {
            // Explicit opt-in: preserve zeroes and optional letter suffix; do not infer codes elsewhere in a description.
            var prefix=Regex.Match(pattern,@"\A(?<code>[0-9]+(?:\s*[A-Za-z])?)(?=\s*(?:[-–—]|$))",RegexOptions.CultureInvariant,options.RegexTimeout);
            if(!prefix.Success) throw new ArgumentException("Code prefix requires digits, optional letter, then a dash or end of input.");
            pattern=Regex.Replace(prefix.Groups["code"].Value,@"\s+","",RegexOptions.CultureInvariant,options.RegexTimeout);
            var parts=Regex.Match(pattern,@"\A(?<digits>[0-9]+)(?<letter>[A-Za-z]?)\z",RegexOptions.CultureInvariant,options.RegexTimeout);
            var letter=parts.Groups["letter"].Value;
            var code=Regex.Escape(parts.Groups["digits"].Value)+(letter.Length>0?@"\s*"+Regex.Escape(letter):@"(?:\s*[A-Za-z])?");
            var boundary=@"[\s\-_.()\[\]{}+,;]";
            regex=new Regex(@"(?:\A|"+boundary+")"+code+@"(?=\z|"+boundary+")",RegexOptions.CultureInvariant|(options.CaseSensitive?RegexOptions.None:RegexOptions.IgnoreCase),options.RegexTimeout);
        }
        comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        if (options.Mode is MatchMode.Regex or MatchMode.Wildcard)
        {
            var expression = options.Mode == MatchMode.Wildcard
                ? "\\A" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "\\z"
                : pattern;
            var flags = RegexOptions.CultureInvariant | RegexOptions.Singleline;
            if (!options.CaseSensitive) flags |= RegexOptions.IgnoreCase;
            if (options.Mode == MatchMode.Wildcard) flags |= RegexOptions.NonBacktracking;
            regex = new Regex(expression, flags, options.RegexTimeout);
        }
    }

    public bool IsMatch(string name, EntryType type = EntryType.File) =>
        IsMatchNormalized(TextNormalizer.Normalize(name, options.NormalizeAccents), type);

    public bool IsMatchNormalized(string name, EntryType type)
    {
        return options.Mode switch
        {
            MatchMode.Contains => name.Contains(pattern, comparison),
            MatchMode.Exact => string.Equals(type == EntryType.File && !options.ExactIncludesExtension
                ? Path.GetFileNameWithoutExtension(name) : name, pattern, comparison),
            MatchMode.StartsWith => name.StartsWith(pattern, comparison),
            MatchMode.EndsWith => name.EndsWith(pattern, comparison),
            MatchMode.ProductCode => ProductCodeMatches(name),
            MatchMode.Wildcard or MatchMode.Regex => regex!.IsMatch(name),
            _ => throw new ArgumentOutOfRangeException(nameof(options.Mode))
        };
    }

    private bool ProductCodeMatches(string name)
    {
        if(options.ExtractProductCodePrefix)return regex!.IsMatch(name);
        var start = 0;
        while (start <= name.Length - pattern.Length)
        {
            var index = name.IndexOf(pattern, start, comparison);
            if (index < 0) return false;
            var end = index + pattern.Length;
            if ((index == 0 || IsCodeSeparator(name[index - 1])) &&
                (end == name.Length || IsCodeSeparator(name[end]))) return true;
            start = index + 1;
        }
        return false;
    }

    public static bool IsCodeSeparator(char value) => char.IsWhiteSpace(value) ||
        value is '-' or '_' or '.' or '(' or ')' or '[' or ']' or '{' or '}' or '+' or ',' or ';';
}
