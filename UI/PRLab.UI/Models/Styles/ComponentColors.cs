using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Styles;

public sealed record ComponentColors
{
    public BaseColor TextColor { get; init; } = BaseColor.Text;
    public BaseColor? IconColor { get; init; }
    public BaseColor? BackgroundColor { get; init; }
    public BaseColor? BorderColor { get; init; }
    public BaseColor? DetailColor { get; init; }
}
