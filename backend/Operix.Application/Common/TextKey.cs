using System.Globalization;
using System.Text;

namespace Operix.Application.Common;

/// <summary>Compares names the way people read them: ignoring case, accents and surrounding spaces.</summary>
public static class TextKey
{
    public static string Of(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            builder.Append(c);
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
