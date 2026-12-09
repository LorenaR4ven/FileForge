using FileForge.Core.Matching;
using FileForge.Core.Models;
using FileForge.Core.Validation;
namespace FileForge.UnitTests;
public sealed class NegativeFilterTests
{
    [Theory][InlineData("","psd","png",true)][InlineData("","psd","psd",false)][InlineData("png,jpg,psd","psd","psd",false)][InlineData("ai,pdf","","ai",true)][InlineData("ai,pdf","","png",false)][InlineData("","","psd",true)]
    public void ExtensionExclusionWins(string include,string exclude,string candidate,bool expected)
    {
        var filter=new NameFilter(new(){Extensions=Split(include),ExcludedExtensions=Split(exclude)});Assert.Equal(expected,filter.Allows("product."+candidate,"."+candidate,EntryType.File));Assert.True(filter.Allows("folder.psd",".psd",EntryType.Directory));
    }
    private static string[] Split(string value)=>value.Split(',',StringSplitOptions.RemoveEmptyEntries);
    [Theory][InlineData("x (Arte).png",false)][InlineData("x(Post).png",false)][InlineData("x ((nested)).png",false)][InlineData("x (broken.png",true)][InlineData("x )broken.png",true)][InlineData("x.png",true)]
    public void ParenthesesAreFilenameOnlyAndRequireACompletePair(string name,bool allowed)=>Assert.Equal(allowed,new NameFilter(new(){ExcludeParentheses=true}).Allows(name,".png",EntryType.File));
    [Fact]public void NegativeTermsCombineWithPositiveAndRespectAccentsAndCase()
    {
        var options=new SearchOptions{NameContains="toalha",NameExcludes=["PÓST","Arte"]};var filter=new NameFilter(options);Assert.False(filter.Allows("Toalha Post.png",".png",EntryType.File));Assert.True(filter.Allows("Toalha Base.png",".png",EntryType.File));Assert.False(filter.Allows("Other.png",".png",EntryType.File));
        Assert.True(new NameFilter(options with{CaseSensitive=true,NameContains="Toalha"}).Allows("Toalha Post.png",".png",EntryType.File));
    }
    [Theory][InlineData(MatchMode.Contains,"Post")][InlineData(MatchMode.Wildcard,"*(Post)*")][InlineData(MatchMode.Regex,@"\(P.st\)")]
    public void NegativePatternsUseTheExistingMatcher(MatchMode mode,string pattern)=>Assert.False(new NameFilter(new(){ExcludePatterns=[pattern],ExcludePatternMode=mode}).Allows("Toalha(Post).png",".png",EntryType.File));
    [Theory][InlineData("001271A - Different (Post).png")][InlineData("001271   A - Different.png")][InlineData("001271 a - Different.jpg")]
    public void ExplicitPrefixNormalizesSuffixSpacingWithoutDroppingZeroes(string name)
    {
        var matcher=new NameMatcher("001271 A - Old description",new(){Mode=MatchMode.ProductCode,ExtractProductCodePrefix=true});Assert.True(matcher.IsMatch(name));Assert.False(matcher.IsMatch(name.TrimStart('0')));
    }
    [Fact]public void InvalidNegativeRegexIsRejectedBeforeScanning()=>Assert.NotNull(TermInput.ValidateOptions(new(){ExcludePatterns=["["],ExcludePatternMode=MatchMode.Regex}));
}
