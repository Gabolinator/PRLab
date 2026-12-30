using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record InteractionColors
{
    public BaseColor? HoverTextColor { get; init; }
    public BaseColor? HoverIconColor { get; init; }
    public BaseColor? HoverBackgroundColor { get; init; }
    public BaseColor? ClickTextColor { get; init; }
    public BaseColor? ClickIconColor { get; init; }
    public BaseColor? ClickBackgroundColor { get; init; }
}
