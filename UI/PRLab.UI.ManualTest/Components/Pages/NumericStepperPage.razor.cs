using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class NumericStepperPage
{
    private decimal Reps { get; set; } = 5;
    private decimal Load { get; set; } = 20;
    private decimal FineLoad { get; set; } = 20.25m;
    private decimal Rest { get; set; } = 60;
    private bool Disabled { get; set; }

    private TextSize LabelSize { get; set; } = NumericStepperPreset.Default.LabelTypography.Size;
    private TextWeight LabelWeight { get; set; } = NumericStepperPreset.Default.LabelTypography.Weight;
    private TextFont LabelFont { get; set; } = NumericStepperPreset.Default.LabelTypography.Font;

    private TextSize InputSize { get; set; } = NumericStepperPreset.Default.InputTypography.Size;
    private TextWeight InputWeight { get; set; } = NumericStepperPreset.Default.InputTypography.Weight;
    private TextFont InputFont { get; set; } = NumericStepperPreset.Default.InputTypography.Font;

    private TextSize ButtonSize { get; set; } = NumericStepperPreset.Default.ButtonTypography.Size;
    private TextWeight ButtonWeight { get; set; } = NumericStepperPreset.Default.ButtonTypography.Weight;
    private TextFont ButtonFont { get; set; } = NumericStepperPreset.Default.ButtonTypography.Font;

    private ComponentTypography PreviewLabelTypography => new()
    {
        Size = LabelSize,
        Weight = LabelWeight,
        Font = LabelFont
    };

    private ComponentTypography PreviewInputTypography => new()
    {
        Size = InputSize,
        Weight = InputWeight,
        Font = InputFont
    };

    private ComponentTypography PreviewButtonTypography => new()
    {
        Size = ButtonSize,
        Weight = ButtonWeight,
        Font = ButtonFont
    };

    private decimal TypographyValue { get; set; } = 5;

    private ColorToken InputTextColor { get; set; } = NumericStepperPreset.Default.InputColors.TextColor;
    private ColorToken? InputBackgroundColor { get; set; } = NumericStepperPreset.Default.InputColors.BackgroundColor;
    private ColorToken? InputBorderColor { get; set; } = NumericStepperPreset.Default.InputColors.BorderColor;

    private ColorToken ButtonTextColor { get; set; } = NumericStepperPreset.Default.ButtonColors.TextColor;
    private ColorToken? ButtonBackgroundColor { get; set; } = NumericStepperPreset.Default.ButtonColors.BackgroundColor;
    private ColorToken? ButtonBorderColor { get; set; } = NumericStepperPreset.Default.ButtonColors.BorderColor;

    private ComponentColors PreviewInputColors => new()
    {
        TextColor = InputTextColor,
        BackgroundColor = InputBackgroundColor,
        BorderColor = InputBorderColor
    };

    private ComponentColors PreviewButtonColors => new()
    {
        TextColor = ButtonTextColor,
        BackgroundColor = ButtonBackgroundColor,
        BorderColor = ButtonBorderColor
    };

    private decimal ColorPreviewValue { get; set; } = 20;
}
