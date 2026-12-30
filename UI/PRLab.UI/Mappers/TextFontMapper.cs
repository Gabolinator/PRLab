using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class TextFontMapper
{
    public static string GetCssValue(TextFont font) => font switch
    {
        TextFont.InterTight => "var(--font-family-inter-tight)",
        TextFont.SourceSansPro => "var(--font-family-source-sans-pro)",
        _ => throw new ArgumentOutOfRangeException(nameof(font), font, "Unknown text font.")
    };
}
