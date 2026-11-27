using System.Text.RegularExpressions;
using FileForge.Core.Matching;
using FileForge.Core.Models;
using FileForge.Core.Validation;

namespace FileForge.UnitTests;

public sealed class MatchingTests
{
    [Theory]
    [InlineData(MatchMode.Contains, "duct", "Product.png", true)]
    [InlineData(MatchMode.Contains, "missing", "Product.png", false)]
    [InlineData(MatchMode.Exact, "Product", "Product.png", true)]
    [InlineData(MatchMode.Exact, "Product", "Product extra.png", false)]
    [InlineData(MatchMode.StartsWith, "Pro", "Product.png", true)]
    [InlineData(MatchMode.StartsWith, "duct", "Product.png", false)]
    [InlineData(MatchMode.EndsWith, ".png", "Product.png", true)]
    [InlineData(MatchMode.EndsWith, "Product", "Product.png", false)]
    [InlineData(MatchMode.Wildcard, "Pro*.?ng", "Product.png", true)]
    [InlineData(MatchMode.Wildcard, "Pro?.png", "Product.png", false)]
    [InlineData(MatchMode.Wildcard, "*.png", "x.png.tmp", false)]
    [InlineData(MatchMode.Wildcard, "[a].png", "[a].png", true)]
    [InlineData(MatchMode.Regex, @"^\d{3}\s", "044 Product.png", true)]
    [InlineData(MatchMode.Regex, @"^\d{3}\s", "1044 Product.png", false)]
    [InlineData(MatchMode.Regex, @"\.png$", "Product.PNG", true)]
    public void MatchesAllModes(MatchMode mode, string term, string name, bool expected) =>
        Assert.Equal(expected, new NameMatcher(term, new() { Mode = mode }).IsMatch(name));

    [Theory]
    [InlineData("044", "044 - Produto.png", true)]
    [InlineData("044", "1044 - Produto.png", false)]
    [InlineData("044 L", "044 L - Releitura.ai", true)]
    [InlineData("044 L", "044 I - Junino.ai", false)]
    [InlineData("044 L", "044 LA - Produto.ai", false)]
    [InlineData("1294", "1294 A - Remendo.ai", true)]
    [InlineData("1294 A", "1294 B - Remendo.ai", false)]
    [InlineData("1294", "12940 - Produto.ai", false)]
    [InlineData("044", "draft_[044]+item.png", true)]
    [InlineData("044", "x044.png", false)]
    [InlineData("044", "044é.png", false)]
    [InlineData("044", "044@item.png", false)]
    [InlineData("044", "(044).png", true)]
    [InlineData("044 L", "044  L.png", false)]
    [InlineData("044", "1044_044.png", true)]
    public void ProductCodesRespectExplicitBoundaries(string term, string name, bool expected) =>
        Assert.Equal(expected, new NameMatcher(term, new() { Mode = MatchMode.ProductCode }).IsMatch(name));

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void CaseAndAccentsAreConfigurable(bool caseSensitive, bool accents, bool expected) =>
        Assert.Equal(expected, new NameMatcher("acao", new()
        { CaseSensitive = caseSensitive, NormalizeAccents = accents }).IsMatch("AÇÃO.png"));

    [Fact]
    public void DecomposedUnicodeIsNormalized() =>
        Assert.True(new NameMatcher("cafe", new()).IsMatch("cafe\u0301.png"));

    [Fact]
    public void ExactExtensionAndDirectorySemantics()
    {
        Assert.True(new NameMatcher("x.png", new() { Mode = MatchMode.Exact, ExactIncludesExtension = true }).IsMatch("x.png"));
        var matcher = new NameMatcher("x", new() { Mode = MatchMode.Exact });
        Assert.False(matcher.IsMatch("x.png", EntryType.Directory));
        Assert.True(matcher.IsMatch("x", EntryType.Directory));
    }

    [Fact]
    public void InputRetainsOriginalsEmptyEntriesDuplicateLinksAndLeadingZeros()
    {
        var entries = TermInput.Prepare(TermInput.Split(" 044 \r\n044\t\tAÇÃO\nacao\n"), new());
        Assert.Equal(6, entries.Count);
        Assert.Equal(" 044 ", entries[0].Original);
        Assert.Equal("044", entries[0].Value);
        Assert.Equal(InputStatus.Duplicate, entries[1].Status);
        Assert.Equal(0, entries[1].DuplicateOf);
        Assert.Equal(2, entries.Count(x => x.Status == InputStatus.Empty));
        Assert.Equal(2, entries.Count(x => x.Status == InputStatus.Duplicate));
    }

    [Fact]
    public void ProgrammaticTermsStayStringsAndPreserveInteriorCharacters()
    {
        var entries = TermInput.Prepare(["001", "1", " 044  L ", null], new());
        Assert.Equal(new[] { "001", "1", "044  L", "" }, entries.Select(x => x.Value));
        Assert.Equal(3, entries.Count(x => x.Status == InputStatus.Valid));
    }

    [Theory]
    [InlineData(MatchMode.Regex)]
    [InlineData(MatchMode.Wildcard)]
    public void PatternSyntaxIsNotCaseFoldedForDeduplication(MatchMode mode)
    {
        var entries = TermInput.Prepare([@"\d", @"\D"], new() { Mode = mode });
        Assert.All(entries, x => Assert.Equal(InputStatus.Valid, x.Status));
    }

    [Fact]
    public void InvalidRegexIsRejected() =>
        Assert.ThrowsAny<ArgumentException>(() => new NameMatcher("[", new() { Mode = MatchMode.Regex }));

    [Fact]
    public void RegexHasFiniteTimeout()
    {
        var matcher = new NameMatcher("^(a+)+$", new() { Mode = MatchMode.Regex, RegexTimeout = TimeSpan.FromMilliseconds(1) });
        Assert.Throws<RegexMatchTimeoutException>(() => matcher.IsMatch(new string('a', 20_000) + "!"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10001)]
    public void InvalidTimeoutIsRejected(int milliseconds) =>
        Assert.NotNull(TermInput.ValidateOptions(new() { RegexTimeout = TimeSpan.FromMilliseconds(milliseconds) }));
}
