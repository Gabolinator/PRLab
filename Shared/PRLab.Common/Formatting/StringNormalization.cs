using System.Text.RegularExpressions;

namespace PRLab.Common.Formatting;

public static class StringNormalization
{
    public static string NormalizeName(string name) => name.Trim();

    public static string? NormalizeOptionalText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    public static string NormalizeNullableString(string? content)
    {
        return !string.IsNullOrWhiteSpace(content)
            ? NormalizeNonNullString(content)
            : string.Empty;
    }

    public static string NormalizeNonNullString(string content)
    {
        return Regex.Replace(
                content.Trim(),
                @"\s+",
                " ")
            .ToLowerInvariant();
    }

    public static string NormalizeNameKey(string content) => Regex.Replace(
        NormalizeNonNullString(content),
        @"[\s\-_]+",
        string.Empty);
}
