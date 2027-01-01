using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record CardStyle
{
    public ComponentColors Colors { get; init; } = new()
    {
        BackgroundColor = SemanticColor.Surface,
        BorderColor = SemanticColor.Border
    };
    public BaseRadius Radius { get; init; } = BaseRadius.Radius4;
    public BaseSize? Padding { get; init; } = BaseSize.Size4;
    public BaseSize? Gap { get; init; } = BaseSize.Size3;
    public CardBorderWidth BorderWidth { get; init; } = CardBorderWidth.Thin;
    public CardBorderStyle BorderStyle { get; init; } = CardBorderStyle.Solid;
    public int Elevation { get; init; }
}

public enum CardBorderWidth { None, Thin, Thick }
public enum CardBorderStyle { Solid, Dashed, Dotted }
