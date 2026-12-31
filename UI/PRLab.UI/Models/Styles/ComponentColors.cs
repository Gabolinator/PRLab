using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record ComponentColors
{
    public ColorToken TextColor { get; init; } = SemanticColor.Foreground;
    public ColorToken? IconColor { get; init; }
    public ColorToken? BackgroundColor { get; init; }
    public ColorToken? BorderColor { get; init; }
    public ColorToken? DetailColor { get; init; }
}
