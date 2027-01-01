using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record ExpandableCardPreset
{
    public CardPreset Card { get; init; } = CardPreset.Default;
    public ExpansionIndicatorPreset Indicator { get; init; } = ExpansionIndicatorPreset.Default;
    public CollapseAnimation Animation { get; init; } = new();

    public static ExpandableCardPreset Default { get; } = new();
}
