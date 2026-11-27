using System.Globalization;
using System.Text;

namespace FileForge.Core.Matching;

public static class TextNormalizer
{
    public static string Normalize(string value, bool removeAccents)
    {
        if (!removeAccents) return value;
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var output = new StringBuilder(decomposed.Length);
        foreach (var rune in decomposed.EnumerateRunes())
            if (Rune.GetUnicodeCategory(rune) != UnicodeCategory.NonSpacingMark)
                output.Append(rune.ToString());
        return output.ToString().Normalize(NormalizationForm.FormC);
    }
}
