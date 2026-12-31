using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record ComponentDimensions
{
    public BaseSize Height { get; init; } = BaseSize.Size11;
    public BaseRadius Radius { get; init; } = BaseRadius.Radius4;
    public BaseSize? Width { get; init; }
}
