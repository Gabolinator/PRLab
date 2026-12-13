using System.Text.RegularExpressions;
using PRLab.Common.Formatting;

namespace PRLab.Domain.Utilities;

public static class FormatingUtilities
{
    public static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }
            
        return name.Trim();
    }

    public static string NormalizeNameKey(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        var normalizedName = StringNormalization.NormalizeNonNullString(name);

        return Regex.Replace(
            normalizedName,
            @"[\s\-_]+",
            string.Empty);
    }

    public static string NormalizeLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            throw new ArgumentException("Language code is required.");
        }

        return StringNormalization.NormalizeNonNullString(languageCode);
    }

    public static string NormalizeLanguageCodeOrDefault(
        string? languageCode,
        string defaultLanguageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return defaultLanguageCode;
        }

        return NormalizeLanguageCode(languageCode);
    }

    public static string LanguageCodeToString(
        LocalizationHelper.Language? languageCode,
        LocalizationHelper.Language defaultLanguageCode)
    {
        return languageCode?.ToString().ToLowerInvariant() ??
               defaultLanguageCode.ToString().ToLowerInvariant();
    }

    public static string? NormalizeDescriptionContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        { 
            return null;
        }
        
        return content.Trim();
    }

    public static string NormalizeEquipmentGroupKey(string groupKey)
    {
        if (string.IsNullOrWhiteSpace(groupKey))
        {
            throw new ArgumentException("Group Key is required.", nameof(groupKey));
        }

        var normalizedName = StringNormalization.NormalizeNonNullString(groupKey);

        return Regex.Replace(
            normalizedName,
            @"[\s\-_]+",
            string.Empty);
    }
}