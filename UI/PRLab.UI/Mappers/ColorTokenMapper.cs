using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

namespace PRLab.UI.Mappers;

public static class ColorTokenMapper
{
    public static string GetCssValue(ColorToken color) => color.Palette is { } palette
        ? PaletteColorMapper.GetCssValue(palette)
        : SemanticColorMapper.GetCssValue(color.Semantic!.Value);

    public static string GetCssValueOrDefault(ColorToken? color, string fallback = "transparent") =>
        color is { } value ? GetCssValue(value) : fallback;
}
