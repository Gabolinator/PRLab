using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record ComponentTypography
{
    public TextSize Size { get; init; } = TextSize.Small;
    public TextWeight Weight { get; init; } = TextWeight.Regular;
    public TextFont Font { get; init; } = TextFont.InterTight;
}
