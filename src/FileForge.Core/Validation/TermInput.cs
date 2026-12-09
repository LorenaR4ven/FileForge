using FileForge.Core.Matching;
using FileForge.Core.Models;

namespace FileForge.Core.Validation;

public static class TermInput
{
    public static IReadOnlyList<string?> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Array.AsReadOnly<string?>(text.Replace("\r\n", "\n").Replace('\r', '\n').Split(['\n', '\t']));
    }

    public static IReadOnlyList<InputEntry> Prepare(IReadOnlyList<string?> terms, SearchOptions options)
    {
        // Regex escapes and wildcard patterns are syntax: \d and \D must never be merged.
        var syntax = options.Mode is MatchMode.Regex or MatchMode.Wildcard;
        var seen = new Dictionary<string, int>(options.CaseSensitive || syntax
            ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        var entries = new List<InputEntry>(terms.Count);
        for (var i = 0; i < terms.Count; i++)
        {
            var value = terms[i]?.Trim() ?? "";
            if (value.Length == 0)
                entries.Add(new(i, terms[i], value, InputStatus.Empty));
            else
            {
                var key = TextNormalizer.Normalize(value, options.NormalizeAccents);
                if (seen.TryGetValue(key, out var first))
                    entries.Add(new(i, terms[i], value, InputStatus.Duplicate, first));
                else
                {
                    seen.Add(key, i);
                    entries.Add(new(i, terms[i], value, InputStatus.Valid));
                }
            }
        }
        return entries.AsReadOnly();
    }

    public static string? ValidateOptions(SearchOptions options)
    {
        if (!Enum.IsDefined(options.Mode)) return "Unknown match mode.";
        if (options.ResultTypes is < ResultTypes.Files or > ResultTypes.Both) return "Invalid result types.";
        if (options.RegexTimeout <= TimeSpan.Zero || options.RegexTimeout > TimeSpan.FromSeconds(10))
            return "Regex timeout must be greater than zero and at most 10 seconds.";
        if (options.ProgressInterval < TimeSpan.Zero) return "Progress interval cannot be negative.";
        if (options.ExcludePatternMode is not (MatchMode.Contains or MatchMode.Wildcard or MatchMode.Regex)) return "Invalid negative pattern mode.";
        if (options.NameExcludes is null || options.ExcludePatterns is null || options.NameContains is null) return "Name filters cannot be null.";
        if (options.ExcludedExtensions is null || options.ExcludedExtensions.Any(x => string.IsNullOrWhiteSpace(x) || x.Trim().TrimStart('.').IndexOfAny(['*', '?', '/', '\\', ':']) >= 0 || x.Trim().TrimStart('.').Length == 0)) return "Invalid excluded extensions.";
        if (options.Extensions is null || options.Extensions.Any(x => string.IsNullOrWhiteSpace(x) ||
            x.Trim().TrimStart('.').IndexOfAny(['*', '?', '/', '\\', ':']) >= 0 || x.Trim().TrimStart('.').Length == 0))
            return "Extensions must be nonempty suffixes, for example .png or ai; wildcards and paths are not accepted.";
        try { _ = new NameFilter(options); } catch (ArgumentException ex) { return "Invalid negative pattern: " + ex.Message; }
        return null;
    }
}
