using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record CardPreset
{
    public CardStyle Style { get; init; } = new();

    public static CardPreset Default { get; } = new();

    public static CardPreset Elevated() => Default with
    {
        Style = Default.Style with { BorderWidth = CardBorderWidth.None, Elevation = 2 }
    };
}
