using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class TextSizeMapper
{
    public static string GetCssValue(TextSize value) => value switch
    {
        TextSize.XXSmall => "var(--font-size-2xs)",
        TextSize.XSmall => "var(--font-size-xs)",
        TextSize.Small => "var(--font-size-sm)",
        TextSize.Medium => "var(--font-size-md)",
        TextSize.Large => "var(--font-size-lg)",
        TextSize.XLarge => "var(--font-size-xl)",
        TextSize.XXLarge => "var(--font-size-2xl)",
        TextSize.XXXLarge => "var(--font-size-3xl)",
        TextSize.Size4XL => "var(--font-size-4xl)",
        TextSize.Size5XL => "var(--font-size-5xl)",
        TextSize.Size6XL => "var(--font-size-6xl)",
        TextSize.Size7XL => "var(--font-size-7xl)",
        TextSize.Size8XL => "var(--font-size-8xl)",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown text size.")
    };
}
