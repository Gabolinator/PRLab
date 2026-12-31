using System.Globalization;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.Components.Base;

public partial class TimerComponent
{
    [Parameter]
    public TimerPreset? Preset { get; set; }

    [Parameter]
    public TimerLayoutPolicy? LayoutPolicy { get; set; }

    [Parameter, EditorRequired]
    public TimerState State { get; set; } = new();

    [Parameter]
    public TimerDisplayMode DisplayMode { get; set; } = TimerDisplayMode.Countdown;

    [Parameter]
    public ProgressDirection ProgressDirection { get; set; } = ProgressDirection.Increasing;

    [Parameter]
    public ComponentColors? Colors { get; set; }

    [Parameter]
    public ComponentColors? PausedColors { get; set; }

    [Parameter]
    public ComponentTypography? LabelTypography { get; set; }

    [Parameter]
    public ComponentTypography? TimeTypography { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public ProgressBarPreset? ProgressPreset { get; set; } = TimerPreset.Default.ProgressPreset;

    [Parameter]
    public ProgressBarPreset? PausedProgressPreset { get; set; } = TimerPreset.Default.PausedProgressPreset;

    [Parameter]
    public ButtonPreset ControlPreset { get; set; } = TimerPreset.Default.ControlPreset;

    [Parameter]
    public ButtonPreset AdjustmentPreset { get; set; } = TimerPreset.Default.AdjustmentPreset;

    [Parameter]
    public ButtonPreset RestartPreset { get; set; } = TimerPreset.Default.RestartPreset;

    [Parameter]
    public SliderPreset? SliderPreset { get; set; } = TimerPreset.Default.SliderPreset;

    [Parameter]
    public SliderPreset? ResumeSliderPreset { get; set; } = TimerPreset.Default.ResumeSliderPreset;

    [Parameter]
    public string? Label { get; set; } = TimerPreset.Default.Label;

    [Parameter]
    public string? PausedLabel { get; set; } = TimerPreset.Default.PausedLabel;

    [Parameter]
    public string? NotStartedLabel { get; set; } = TimerPreset.Default.NotStartedLabel;

    [Parameter]
    public string? CompletedLabel { get; set; } = TimerPreset.Default.CompletedLabel;

    [Parameter]
    public string? SliderText { get; set; } = TimerPreset.Default.SliderText;

    [Parameter]
    public string? ResumeSliderText { get; set; } = TimerPreset.Default.ResumeSliderText;

    [Parameter]
    public string? StartSliderText { get; set; } = TimerPreset.Default.StartSliderText;

    [Parameter]
    public string? RestartSliderText { get; set; } = TimerPreset.Default.RestartSliderText;

    [Parameter]
    public string? AdjustmentUnit { get; set; } = TimerPreset.Default.AdjustmentUnit;

    [Parameter]
    public TimeSpan? AdjustmentStep { get; set; } = TimerPreset.Default.AdjustmentStep;

    [Parameter]
    public string AriaLabel { get; set; } = "Timer";

    [Parameter]
    public EventCallback OnStartClicked { get; set; }

    [Parameter]
    public EventCallback OnPauseClicked { get; set; }

    [Parameter]
    public EventCallback OnResumeClicked { get; set; }

    [Parameter]
    public EventCallback OnRestartClicked { get; set; }

    [Parameter]
    public EventCallback<TimeSpan> OnTimeAdjustment { get; set; }

    [Parameter]
    public EventCallback OnSlideCompleted { get; set; }

    private TimerPreset EffectivePreset => Preset ?? TimerPreset.Default;
    private TimerStateLayout CurrentLayout => (LayoutPolicy ?? EffectivePreset.LayoutPolicy).GetLayout(State.Status);

    private ComponentColors EffectiveColors => State.Status == TimerStatus.Paused
        ? PausedColors ?? Colors ?? EffectivePreset.PausedColors
        : Colors ?? EffectivePreset.Colors;

    private ComponentTypography EffectiveLabelTypography => LabelTypography ?? EffectivePreset.LabelTypography;
    private ComponentTypography EffectiveTimeTypography => TimeTypography ?? EffectivePreset.TimeTypography;
    private ComponentDimensions EffectiveDimensions => Dimensions ?? EffectivePreset.Dimensions;
    private ProgressBarPreset? EffectiveProgressPreset => State.Status == TimerStatus.Paused ? PausedProgressPreset : ProgressPreset;

    private string? CurrentLabel => State.Status switch
    {
        TimerStatus.Paused => PausedLabel,
        TimerStatus.NotStarted => NotStartedLabel,
        TimerStatus.Completed => CompletedLabel,
        _ => Label
    };

    private bool ShowAdjustments => CurrentLayout.ShowAdjustments && AdjustmentStep is { } step && step > TimeSpan.Zero;

    private bool ShowHeaderRestart => CurrentLayout.ShowRestart && OnRestartClicked.HasDelegate;

    private SliderPreset? EffectiveSliderPreset => State.Status == TimerStatus.Paused ? ResumeSliderPreset : SliderPreset;

    private bool ShowSlider => EffectiveSliderPreset is not null &&
        CurrentLayout.Controls is TimerControlLayout.Slider or TimerControlLayout.ButtonAndSlider;

    private bool ShowControlButton => CurrentLayout.Controls is TimerControlLayout.Button or TimerControlLayout.ButtonAndSlider ||
        (CurrentLayout.Controls == TimerControlLayout.Slider && EffectiveSliderPreset is null);

    private string? CurrentSliderText => State.Status switch
    {
        TimerStatus.NotStarted => StartSliderText,
        TimerStatus.Paused => ResumeSliderText,
        TimerStatus.Completed => RestartSliderText,
        _ => SliderText
    };

    private EventCallback CurrentSliderCallback => State.Status switch
    {
        TimerStatus.NotStarted => OnStartClicked,
        TimerStatus.Paused => OnResumeClicked,
        TimerStatus.Completed => OnRestartClicked,
        _ => OnSlideCompleted
    };

    private Icon ControlIcon => State.Status switch
    {
        TimerStatus.Running => Icon.Pause,
        TimerStatus.Completed => Icon.CircularArrowClockwise,
        _ => Icon.Play
    };

    private string ControlLabel => State.Status switch
    {
        TimerStatus.Running => "Pause timer",
        TimerStatus.Paused => "Resume timer",
        TimerStatus.Completed => "Restart timer",
        _ => "Start timer"
    };

    private string FormattedTime => FormatTime(DisplayMode == TimerDisplayMode.Countdown ? State.RemainingTime : State.ElapsedTime);

    private double? DisplayedProgress
    {
        get
        {
            if (State.Progress is not { } progress)
            {
                return null;
            }

            var normalized = double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 100);
            return ProgressDirection == ProgressDirection.Decreasing ? 100 - normalized : normalized;
        }
    }

    private string TokenStyle => CssStyleHelper.Build(
        ("--timer-background", ColorTokenMapper.GetCssValueOrDefault(EffectiveColors.BackgroundColor)),
        ("--timer-border", ColorTokenMapper.GetCssValueOrDefault(EffectiveColors.BorderColor)),
        ("--timer-width", EffectiveDimensions.Width is { } width ? BaseWidthMapper.GetCssValue(width) : "100%"),
        ("--timer-height", BaseHeightMapper.GetCssValue(EffectiveDimensions.Height)),
        ("--timer-radius", BaseRadiusMapper.GetCssValue(EffectiveDimensions.Radius)));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue<TimerPreset?>(nameof(Preset), out var preset))
        {
            ApplyPreset(preset ?? TimerPreset.Default);
        }

        return base.SetParametersAsync(parameters);
    }

    private static string AdjustmentText(TimeSpan adjustment) =>
        adjustment.TotalSeconds.ToString("+0.###;−0.###;0", CultureInfo.InvariantCulture);

    private string FormatTime(TimeSpan? time)
    {
        if (time is null)
        {
            return "--:--";
        }

        var totalSeconds = Math.Max(0, time.Value.TotalSeconds);
        var seconds = (long)(DisplayMode == TimerDisplayMode.Countdown ? Math.Ceiling(totalSeconds) : Math.Floor(totalSeconds));
        var hours = seconds / 3600;
        var minutes = seconds / 60 % 60;
        var remainder = seconds % 60;

        return hours > 0
            ? FormattableString.Invariant($"{hours:00}:{minutes:00}:{remainder:00}")
            : FormattableString.Invariant($"{minutes:00}:{remainder:00}");
    }

    private Task HandleControlClick() => State.Status switch
    {
        TimerStatus.Running => OnPauseClicked.InvokeAsync(),
        TimerStatus.Paused => OnResumeClicked.InvokeAsync(),
        TimerStatus.Completed => OnRestartClicked.InvokeAsync(),
        _ => OnStartClicked.InvokeAsync()
    };

    private void ApplyPreset(TimerPreset preset)
    {
        LayoutPolicy = null;
        Colors = null;
        PausedColors = null;
        LabelTypography = null;
        TimeTypography = null;
        Dimensions = null;
        ProgressPreset = preset.ProgressPreset;
        PausedProgressPreset = preset.PausedProgressPreset;
        ControlPreset = preset.ControlPreset;
        AdjustmentPreset = preset.AdjustmentPreset;
        RestartPreset = preset.RestartPreset;
        SliderPreset = preset.SliderPreset;
        ResumeSliderPreset = preset.ResumeSliderPreset;
        Label = preset.Label;
        PausedLabel = preset.PausedLabel;
        NotStartedLabel = preset.NotStartedLabel;
        CompletedLabel = preset.CompletedLabel;
        SliderText = preset.SliderText;
        ResumeSliderText = preset.ResumeSliderText;
        StartSliderText = preset.StartSliderText;
        RestartSliderText = preset.RestartSliderText;
        AdjustmentUnit = preset.AdjustmentUnit;
        AdjustmentStep = preset.AdjustmentStep;
    }
}
