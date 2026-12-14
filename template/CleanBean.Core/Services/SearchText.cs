using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CleanBean.Core.Services;

/// <summary>
/// Text helpers for the site search: accent folding and splitting a search into words,
/// so "cafe" finds "café" and "coffee" finds the Coffee category.
/// </summary>
public static class SearchText
{
    /// <summary>The shortest word that is matched against category names and dietary labels.</summary>
    public const int MinLabelWordLength = 3;

    /// <summary>Removes accents: "Café Frappé" becomes "Cafe Frappe". Case is kept.</summary>
    public static string Fold(string text)
    {
        string decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>The words of a text, folded and lower case.</summary>
    public static string[] Words(string text) =>
        Regex.Split(Fold(text).ToLowerInvariant(), @"[^\p{L}\p{N}]+")
            .Where(word => word.Length > 0)
            .ToArray();

    /// <summary>True when <paramref name="word"/> starts any word of <paramref name="label"/>.</summary>
    public static bool StartsAWordOf(string word, IEnumerable<string> label) =>
        label.Any(labelWord => labelWord.StartsWith(word, StringComparison.Ordinal));
}
