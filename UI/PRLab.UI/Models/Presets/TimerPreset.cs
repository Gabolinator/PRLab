using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Timers;
using PRLab.UI.Models.Styles;
using SliderStylePreset = PRLab.UI.Models.Presets.SliderPreset;

namespace PRLab.UI.Models.Presets;

public sealed record TimerPreset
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

    public ComponentTypography LabelTypography { get; init; } = new() { Size = TextSize.Size13, Weight = TextWeight.SemiBold };
    public ComponentTypography TimeTypography { get; init; } = new() { Size = TextSize.Size80, Weight = TextWeight.SemiBold };
    public ComponentDimensions Dimensions { get; init; } = new() { Width = BaseWidth.Width350, Height = BaseHeight.Height259, Radius = BaseRadius.Radius30 };

    public ProgressBarPreset? ProgressPreset { get; init; } = ProgressBarPreset.Timer();
    public ProgressBarPreset? PausedProgressPreset { get; init; } = ProgressBarPreset.Timer() with { ProgressColor = SemanticColor.Warning };
    public ButtonPreset ControlPreset { get; init; } = ButtonPreset.Pause() with { AriaLabel = "Pause timer" };
    public ButtonPreset AdjustmentPreset { get; init; } = ButtonPreset.TimeAdjustment() with
    {
        FullWidth = false,
        Dimensions = ButtonPreset.Default.Dimensions with { Width = BaseWidth.Width52 }
    };
    public ButtonPreset RestartPreset { get; init; } = ButtonPreset.Transparent() with
    {
        Icon = Icon.CircularArrowClockwise,
        Color = SemanticColor.ForegroundInverseMuted
    };

    public SliderPreset? SliderPreset { get; init; } = SliderStylePreset.Progression() with { Label = "Slide to complete" };
    public SliderPreset? ResumeSliderPreset { get; init; } = SliderStylePreset.Resume();

    public string? Label { get; init; } = "TIMER";
    public string? PausedLabel { get; init; } = "PAUSED";
    public string? NotStartedLabel { get; init; } = "READY";
    public string? CompletedLabel { get; init; } = "COMPLETED";
    public string? SliderText { get; init; } = "Slide to complete";
    public string? ResumeSliderText { get; init; } = "Slide to resume";
    public string? StartSliderText { get; init; } = "Slide to start";
    public string? RestartSliderText { get; init; } = "Slide to restart";
    public string? AdjustmentUnit { get; init; } = "sec";
    public TimeSpan? AdjustmentStep { get; init; } = TimeSpan.FromSeconds(10);

    public static TimerPreset Default { get; } = new();

    public static TimerPreset WithAdjustments() => Default;

    public static TimerPreset WithoutAdjustments() => Default with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            NotStarted = Default.LayoutPolicy.NotStarted with { ShowAdjustments = false },
            Running = Default.LayoutPolicy.Running with { ShowAdjustments = false }
        }
    };

    public static TimerPreset WithoutCompletionSlider() => Default with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            Running = Default.LayoutPolicy.Running with { Controls = TimerControlLayout.Button }
        }
    };

    public static TimerPreset StartWithSlider() => Default with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            NotStarted = Default.LayoutPolicy.NotStarted with { Controls = TimerControlLayout.Slider }
        }
    };

    public static TimerPreset ResumeWithButton() => Default with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            Paused = Default.LayoutPolicy.Paused with { Controls = TimerControlLayout.Button }
        }
    };

    public static TimerPreset LightPausedText() => Default with
    {
        PausedColors = Default.PausedColors with { TextColor = PaletteColor.Neutral450 }
    };
}
