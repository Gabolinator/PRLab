using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record NumericStepperPreset
{
    public ComponentColors Colors { get; init; } = new() { TextColor = SemanticColor.ForegroundMuted, BackgroundColor = SemanticColor.SurfaceSecondary };
    public ComponentColors InputColors { get; init; } = new() { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.Surface, BorderColor = SemanticColor.Border };
    public ComponentColors ButtonColors { get; init; } = new() { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.Surface };

    public ComponentColors ControlColors
    {
        get => InputColors;
        init
        {
            InputColors = value;
            ButtonColors = ButtonColors with
            {
                TextColor = value.TextColor,
                BackgroundColor = value.BackgroundColor
            };
        }
    }
    public InteractionColors InteractionColors { get; init; } = new()
    {
        HoverBackgroundColor = SemanticColor.SurfaceNeutral,
        HoverTextColor = SemanticColor.OnSurfaceNeutral,
        ClickBackgroundColor = SemanticColor.PrimarySubtle,
        ClickTextColor = SemanticColor.OnPrimarySubtle
    };
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Radius4, Width = BaseSize.Size44 };
    public ComponentDimensions ControlDimensions { get; init; } = new() { Radius = BaseRadius.Radius2, Height = BaseSize.Size11 };
    public ComponentTypography LabelTypography { get; init; } = new() { Size = TextSize.Small, Weight = TextWeight.SemiBold };
    public ComponentTypography InputTypography { get; init; } = new() { Size = TextSize.XLarge, Weight = TextWeight.Bold };
    public ComponentTypography ButtonTypography { get; init; } = new() { Size = TextSize.XXLarge, Weight = TextWeight.Medium };

    public NumericStepperTexts Texts { get; init; } = new();

    public NumericInputMode InputMode { get; init; } = NumericInputMode.Decimal;
    public decimal Step { get; init; } = 1;
    public decimal Min { get; init; }
    public decimal Max { get; init; } = decimal.MaxValue;

    public static NumericStepperPreset Default { get; } = new();

    public static NumericStepperPreset Repetitions(NumericStepperTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        InputMode = NumericInputMode.Integer,
        Min = 1
    };

    public static NumericStepperPreset Load(NumericStepperTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        Step = 2.5m
    };

    public static NumericStepperPreset Rest(NumericStepperTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        InputMode = NumericInputMode.Integer,
        Step = 15
    };
}
