using CommunityToolkit.Mvvm.ComponentModel;
using FileForge.Core.Matching;
using FileForge.Core.Models;
using FileForge.Core.Validation;
using FileForge.Desktop.Models;
using System.Globalization;

namespace FileForge.Desktop.ViewModels;

public sealed class SearchConfigurationViewModel : ObservableObject
{
    private string sourcePath = "", singleText = "", bulkText = "";
    private int modeIndex;
    private MatchMode singleMatch = MatchMode.Contains, bulkMatch = MatchMode.ProductCode;
    private ResultTypes target = ResultTypes.Files;
    private bool recursive = true, caseSensitive, ignoreAccents = true, includeHidden, exactIncludesExtension;
    private string regexTimeoutText = "100";
    public event Action? Changed;
    public ExtensionFiltersViewModel ExtensionFilters { get; } = new();
    public ExtensionSelectorViewModel Extensions => ExtensionFilters.Include;
    public ExtensionSelectorViewModel ExcludedExtensions => ExtensionFilters.Exclude;
    public NameFiltersViewModel NameFilters { get; } = new();
    private bool extractCode;
    public bool ExtractProductCodePrefix {get=>extractCode;set {if(SetProperty(ref extractCode,value))NotifyChanged();}}
    public bool ShowProductCodeOption=>MatchMode==MatchMode.ProductCode;
    public string SourcePath { get => sourcePath; set { if (SetProperty(ref sourcePath, value)) NotifyChanged(); } }
    public string SingleText { get => singleText; set { if (SetProperty(ref singleText, value)) NotifyChanged(); } }
    public string BulkText { get => bulkText; set { if (SetProperty(ref bulkText, value)) NotifyChanged(); } }
    public int ModeIndex
    {
        get => modeIndex;
        set
        {
            if (!SetProperty(ref modeIndex, value)) return;
            OnPropertyChanged(nameof(IsBulk)); OnPropertyChanged(nameof(MatchMode));
            NotifyChanged();
        }
    }
    public bool IsBulk => ModeIndex == 1;
    public MatchMode MatchMode
    {
        get => IsBulk ? bulkMatch : singleMatch;
        set
        {
            if (IsBulk ? SetProperty(ref bulkMatch, value) : SetProperty(ref singleMatch, value)) NotifyChanged();
        }
    }
    public ResultTypes Target
    {
        get => target;
        set { if (SetProperty(ref target, value)) { OnPropertyChanged(nameof(CanFilterExtensions)); NotifyChanged(); } }
    }
    public bool CanFilterExtensions => Target != ResultTypes.Directories;
    public bool ShowRegexOptions => MatchMode == MatchMode.Regex;
    public bool ShowExactOption => MatchMode == MatchMode.Exact && CanFilterExtensions;
    public bool Recursive { get => recursive; set { if (SetProperty(ref recursive, value)) NotifyChanged(); } }
    public bool CaseSensitive { get => caseSensitive; set { if (SetProperty(ref caseSensitive, value)) NotifyChanged(); } }
    public bool IgnoreAccents { get => ignoreAccents; set { if (SetProperty(ref ignoreAccents, value)) NotifyChanged(); } }
    public bool IncludeHidden { get => includeHidden; set { if (SetProperty(ref includeHidden, value)) NotifyChanged(); } }
    public bool ExactIncludesExtension { get => exactIncludesExtension; set { if (SetProperty(ref exactIncludesExtension, value)) NotifyChanged(); } }
    public string RegexTimeoutText
    {
        get => regexTimeoutText;
        set { if (SetProperty(ref regexTimeoutText, value)) { OnPropertyChanged(nameof(RegexTimeoutMilliseconds)); NotifyChanged(); } }
    }
    public double RegexTimeoutMilliseconds
    {
        get => double.TryParse(RegexTimeoutText, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : double.NaN;
        set => RegexTimeoutText = value.ToString(CultureInfo.InvariantCulture);
    }
    public string InputSummary
    {
        get
        {
            var inputs = TermInput.Prepare(GetTerms(), GetOptions());
            if (GetTerms().All(string.IsNullOrWhiteSpace)) return "";
            var valid = inputs.Count(x => x.Status == InputStatus.Valid);
            var duplicate = inputs.Count(x => x.Status == InputStatus.Duplicate);
            var empty = inputs.Count(x => x.Status == InputStatus.Empty);
            return $"{valid} {(valid == 1 ? "term" : "terms")}" +
                (duplicate > 0 ? $" · {duplicate} {(duplicate == 1 ? "duplicate" : "duplicates")}" : "") +
                (empty > 0 ? $" · {empty} empty" : "");
        }
    }
    public IReadOnlyList<Choice<MatchMode>> MatchModes { get; } = new[]
    {
        new Choice<MatchMode>(MatchMode.Contains, "Contains", "Literal text anywhere in the full name."),
        new(MatchMode.Exact, "Exact", "Full name; file extension excluded by default. Directory names remain intact."),
        new(MatchMode.StartsWith, "Starts with", "Literal prefix of the full name."),
        new(MatchMode.EndsWith, "Ends with", "Literal suffix, including the extension."),
        new(MatchMode.ProductCode, "Product code", "Literal code bounded by whitespace or - _ . ( ) [ ] { } + , ;"),
        new(MatchMode.Wildcard, "Wildcard", "Whole name: * matches any sequence, ? matches one character."),
        new(MatchMode.Regex, "Regular expression", "A .NET regular expression on the full name, with a finite timeout.")
    };
    public IReadOnlyList<Choice<ResultTypes>> Targets { get; } = new[]
    {
        new Choice<ResultTypes>(ResultTypes.Files, "Files only"), new(ResultTypes.Directories, "Folders only"), new(ResultTypes.Both, "Files and folders")
    };
    public string MatchDescription => MatchModes.First(x => x.Value == MatchMode).Description;
    public SearchConfigurationViewModel() { ExtensionFilters.Changed+=NotifyChanged;NameFilters.Changed+=NotifyChanged; }
    public IReadOnlyList<string?> GetTerms() => IsBulk ? TermInput.Split(BulkText) : new string?[] { SingleText };
    public SearchOptions GetOptions() => new()
    {
        Mode = MatchMode, ResultTypes = Target, Recursive = Recursive, CaseSensitive = CaseSensitive,
        NormalizeAccents = IgnoreAccents, IncludeHidden = IncludeHidden, ExactIncludesExtension = ExactIncludesExtension,
        Extensions = Extensions.GetExtensions(), ExcludedExtensions=ExcludedExtensions.GetExtensions(),
        ExtractProductCodePrefix=ExtractProductCodePrefix, NameContains=NameFilters.NameContains,NameExcludes=NameFilters.Negatives,ExcludeParentheses=NameFilters.ExcludeParentheses,ExcludePatterns=NameFilters.Patterns,ExcludePatternMode=NameFilters.PatternMode,
        RegexTimeout = MatchMode != MatchMode.Regex ? TimeSpan.FromMilliseconds(100)
            : double.IsFinite(RegexTimeoutMilliseconds) && RegexTimeoutMilliseconds is > 0 and <= 10000
                ? TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds) : TimeSpan.Zero
    };
    public SearchRequest Snapshot() => new(SourcePath.Trim(), GetTerms().ToArray(), GetOptions());
    public string? Validate() => Validate(Snapshot());
    public static string? Validate(SearchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SourcePath)) return "Choose a search location.";
        try { _ = Path.GetFullPath(request.SourcePath); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return "Invalid search location: " + ex.Message; }
        var validation = TermInput.ValidateOptions(request.Options);
        if (validation is not null) return validation;
        var inputs = TermInput.Prepare(request.Terms, request.Options).Where(x => x.Status == InputStatus.Valid).ToArray();
        if (inputs.Length == 0) return "Enter at least one nonempty search term.";
        foreach (var input in inputs)
            try { _ = new NameMatcher(input.Value, request.Options); }
            catch (Exception ex) when(ex is ArgumentException or System.Text.RegularExpressions.RegexMatchTimeoutException) { return $"Invalid pattern '{input.Value}': {ex.Message}"; }
        return null;
    }
    private void NotifyChanged()
    {
        OnPropertyChanged(nameof(InputSummary)); OnPropertyChanged(nameof(MatchDescription));
        OnPropertyChanged(nameof(ShowProductCodeOption));
        OnPropertyChanged(nameof(ShowRegexOptions)); OnPropertyChanged(nameof(ShowExactOption));
        Changed?.Invoke();
    }
}
