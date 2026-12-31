using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class TextPage
{
    private string SampleText { get; set; } = "Ready for your next workout";
    private TextSize SelectedSize { get; set; } = TextSize.XXLarge;
    private TextWeight SelectedWeight { get; set; } = TextWeight.Regular;
    private TextFont SelectedFont { get; set; } = TextFont.InterTight;
    private ColorToken SelectedColor { get; set; } = SemanticColor.Foreground;

    private ComponentTypography PreviewTypography => new()
    {
        Size = SelectedSize,
        Weight = SelectedWeight,
        Font = SelectedFont
    };
}
