using System.ComponentModel;

using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.DesignTokens;

[TypeConverter(typeof(ColorTokenConverter))]
public readonly record struct ColorToken
{
    private readonly PaletteColor? _palette;
    private readonly SemanticColor _semantic;

    public ColorToken(PaletteColor color) => _palette = color;
    public ColorToken(SemanticColor color) => _semantic = color;

    public PaletteColor? Palette => _palette;
    public SemanticColor? Semantic => _palette is null ? _semantic : null;

    public static IEnumerable<ColorToken> All =>
        Enum.GetValues<SemanticColor>().Select(color => (ColorToken)color)
            .Concat(Enum.GetValues<PaletteColor>().Select(color => (ColorToken)color));

    public static implicit operator ColorToken(PaletteColor color) => new(color);
    public static implicit operator ColorToken(SemanticColor color) => new(color);

    public override string ToString() => _palette?.ToString() ?? _semantic.ToString();
}
