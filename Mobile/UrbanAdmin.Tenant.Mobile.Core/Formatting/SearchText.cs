using System.Globalization;
using System.Text;

namespace UrbanAdmin.Tenant.Mobile.Core.Formatting;

// 034-ui-flow-polish US3 (FR-021): list search ignores case, accents and surrounding spaces.
public static class SearchText
{
    public static bool Matches(string? haystack, string? needle)
    {
        var search = Fold(needle);
        return search.Length == 0 || Fold(haystack).Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static string Fold(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var kept = text.Trim().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return new string(kept.ToArray());
    }
}
