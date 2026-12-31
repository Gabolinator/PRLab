using PRLab.UI.Models.Content;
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

    public ComponentTypography LabelTypography { get; init; } = new() { Size = TextSize.Small, Weight = TextWeight.SemiBold };
    public ComponentTypography TimeTypography { get; init; } = new() { Size = TextSize.Size8XL, Weight = TextWeight.SemiBold };
    public ComponentDimensions Dimensions { get; init; } = new() { Width = BaseSize.Size88, Height = BaseSize.Size64, Radius = BaseRadius.Radius8 };

    public ProgressBarPreset? ProgressPreset { get; init; } = ProgressBarPreset.Timer();
    public ProgressBarPreset? PausedProgressPreset { get; init; } = ProgressBarPreset.Timer() with { ProgressColor = SemanticColor.Warning };
    public ButtonPreset StartControlPreset { get; init; } = ButtonPreset.Play();
    public ButtonPreset PauseControlPreset { get; init; } = ButtonPreset.Pause();
    public ButtonPreset ResumeControlPreset { get; init; } = ButtonPreset.Pause() with { Icon = Icon.Play };
    public ButtonPreset RestartControlPreset { get; init; } = ButtonPreset.Pause() with { Icon = Icon.CircularArrowClockwise };
    public ButtonPreset AdjustmentPreset { get; init; } = ButtonPreset.TimeAdjustment() with
    {
        FullWidth = false,
        Dimensions = ButtonPreset.Default.Dimensions with { Width = BaseSize.Size13 }
    };
    // The header restart action uses its own presentation, independently of the completed-state control.
    public ButtonPreset RestartPreset { get; init; } = ButtonPreset.Transparent() with
    {
        Icon = Icon.CircularArrowClockwise,
        Color = SemanticColor.ForegroundInverseMuted
    };

    public SliderPreset? SliderPreset { get; init; } = SliderStylePreset.Progression();
    public SliderPreset? ResumeSliderPreset { get; init; } = SliderStylePreset.Resume();

    public TimerTexts Texts { get; init; } = new();
    public TimeSpan? AdjustmentStep { get; init; } = TimeSpan.FromSeconds(10);

    public static TimerPreset Default { get; } = new();

    public static TimerPreset NotStarted(TimerTexts? texts = null) => WithAdjustments(texts);

    public static TimerPreset Running(TimerTexts? texts = null) => WithAdjustments(texts);

    public static TimerPreset Paused(TimerTexts? texts = null) => WithAdjustments(texts);

    public static TimerPreset Completed(TimerTexts? texts = null) => WithoutAdjustments(texts);

    public static TimerPreset WithAdjustments(TimerTexts? texts = null) => Default with { Texts = texts ?? Default.Texts };

    public static TimerPreset WithoutAdjustments(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        LayoutPolicy = Default.LayoutPolicy with
        {
            NotStarted = Default.LayoutPolicy.NotStarted with { ShowAdjustments = false },
            Running = Default.LayoutPolicy.Running with { ShowAdjustments = false }
        }
    };

    public static TimerPreset WithoutCompletionSlider(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        LayoutPolicy = Default.LayoutPolicy with
        {
            Running = Default.LayoutPolicy.Running with { Controls = TimerControlLayout.Button }
        }
    };

    public static TimerPreset StartWithSlider(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        LayoutPolicy = Default.LayoutPolicy with
        {
            NotStarted = Default.LayoutPolicy.NotStarted with { Controls = TimerControlLayout.Slider }
        }
    };

    public static TimerPreset ResumeWithButton(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        LayoutPolicy = Default.LayoutPolicy with
        {
            Paused = Default.LayoutPolicy.Paused with { Controls = TimerControlLayout.Button }
        }
    };

    public static TimerPreset RestartWithSlider(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        LayoutPolicy = Default.LayoutPolicy with
        {
            Completed = TimerStateLayout.Completed() with { Controls = TimerControlLayout.Slider }
        }
    };

    public static TimerPreset RunningTimeOnly(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        LayoutPolicy = Default.LayoutPolicy with
        {
            Running = new TimerStateLayout { ShowLabel = false, ShowProgress = false, Controls = TimerControlLayout.None }
        }
    };

    public static TimerPreset LightPausedText(TimerTexts? texts = null) => Default with
    {
        Texts = texts ?? Default.Texts,
        PausedColors = Default.PausedColors with { TextColor = PaletteColor.Neutral450 }
    };
}
