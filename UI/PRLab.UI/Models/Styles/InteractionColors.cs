using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record InteractionColors
{
    public ColorToken? HoverTextColor { get; init; }
    public ColorToken? HoverIconColor { get; init; }
    public ColorToken? HoverBackgroundColor { get; init; }
    public ColorToken? ClickTextColor { get; init; }
    public ColorToken? ClickIconColor { get; init; }
    public ColorToken? ClickBackgroundColor { get; init; }
}
