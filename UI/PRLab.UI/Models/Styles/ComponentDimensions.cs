using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record ComponentDimensions
{
    public BaseHeight Height { get; init; } = BaseHeight.Height44;
    public BaseRadius Radius { get; init; } = BaseRadius.Radius16;
    public BaseWidth? Width { get; init; }
}
