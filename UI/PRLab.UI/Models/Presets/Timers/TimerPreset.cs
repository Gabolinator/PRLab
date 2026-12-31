using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Timers;
using PRLab.UI.Models.Styles;
using SliderStylePreset = PRLab.UI.Models.Presets.SliderPreset;

namespace PRLab.UI.Models.Presets;

public sealed partial record TimerPreset
{
    public TimerLayoutPolicy LayoutPolicy { get; init; } = TimerLayoutPolicy.Default;

    public ComponentColors Colors { get; init; } = new()
    {
        BackgroundColor = SemanticColor.SurfaceInverse,
        TextColor = SemanticColor.ForegroundInverse,
        DetailColor = SemanticColor.ForegroundInverseMuted
    };

    public ComponentColors PausedColors { get; init; } = new()
    {
        BackgroundColor = SemanticColor.SurfaceInverse,
        TextColor = SemanticColor.ForegroundMuted,
        DetailColor = SemanticColor.ForegroundInverseMuted
    };

    public ComponentTypography LabelTypography { get; init; } = new() { Size = TextSize.Small, Weight = TextWeight.SemiBold };
    public ComponentTypography TimeTypography { get; init; } = new() { Size = TextSize.Size8XL, Weight = TextWeight.SemiBold };
    public ComponentDimensions Dimensions { get; init; } = new() { Width = BaseSize.Size88, Height = BaseSize.Size64, Radius = BaseRadius.Radius8 };

    public ProgressBarPreset? ProgressPreset { get; init; } = ProgressBarPreset.Timer();
    public ProgressBarPreset? PausedProgressPreset { get; init; } = ProgressBarPreset.Timer() with { ProgressColor = SemanticColor.Warning };
    public ButtonPreset StartControlPreset { get; init; } = ButtonPreset.Play();
    public ButtonPreset PauseControlPreset { get; init; } = ButtonPreset.Pause();
    public ButtonPreset ResumeControlPreset { get; init; } = ButtonPreset.Play();
    public ButtonPreset RestartControlPreset { get; init; } = ButtonPreset.Restart();
    public ButtonPreset AdjustmentPreset { get; init; } = ButtonPreset.TimeAdjustment() with
    {
        FullWidth = false,
        Dimensions = ButtonPreset.Default.Dimensions with { Width = BaseSize.Size13 }
    };
    // The header restart action uses its own presentation, independently of the completed-state control.
    public ButtonPreset RestartPreset { get; init; } = ButtonPreset.Transparent(IconType.CircularArrowClockwise) with
    {
        Color = PaletteColor.Amber100,//SemanticColor.ForegroundInverseMuted
    };

    public SliderPreset? SliderPreset { get; init; } = SliderStylePreset.Progression();
    public SliderPreset? ResumeSliderPreset { get; init; } = SliderStylePreset.Resume();

    public TimerTexts Texts { get; init; } = new();
    public TimeSpan? AdjustmentStep { get; init; } = TimeSpan.FromSeconds(10);

    public static TimerPreset Default { get; } = new();
}
