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
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Radius16, Width = BaseWidth.Width171 };
    public ComponentDimensions ControlDimensions { get; init; } = new() { Radius = BaseRadius.Radius10, Height = BaseHeight.Height44 };
    public ComponentTypography LabelTypography { get; init; } = new() { Size = TextSize.Size13, Weight = TextWeight.SemiBold };
    public ComponentTypography InputTypography { get; init; } = new() { Size = TextSize.Size21, Weight = TextWeight.Bold };
    public ComponentTypography ButtonTypography { get; init; } = new() { Size = TextSize.Size22, Weight = TextWeight.Medium };

    public NumericInputMode InputMode { get; init; } = NumericInputMode.Decimal;
    public decimal Step { get; init; } = 1;
    public decimal Min { get; init; }
    public decimal Max { get; init; } = decimal.MaxValue;

    public static NumericStepperPreset Default { get; } = new();

    public static NumericStepperPreset Repetitions() => Default with
    {
        InputMode = NumericInputMode.Integer,
        Min = 1
    };

    public static NumericStepperPreset Load() => Default with
    {
        Step = 2.5m
    };

    public static NumericStepperPreset Rest() => Default with
    {
        InputMode = NumericInputMode.Integer,
        Step = 15
    };
}
