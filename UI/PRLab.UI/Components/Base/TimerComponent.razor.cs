using PRLab.UI.Models.Content;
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
    public ButtonPreset StartControlPreset { get; set; } = TimerPreset.Default.StartControlPreset;

    [Parameter]
    public ButtonPreset PauseControlPreset { get; set; } = TimerPreset.Default.PauseControlPreset;

    [Parameter]
    public ButtonPreset ResumeControlPreset { get; set; } = TimerPreset.Default.ResumeControlPreset;

    [Parameter]
    public ButtonPreset RestartControlPreset { get; set; } = TimerPreset.Default.RestartControlPreset;

    [Parameter]
    public ButtonPreset AdjustmentPreset { get; set; } = TimerPreset.Default.AdjustmentPreset;

    [Parameter]
    public ButtonPreset RestartPreset { get; set; } = TimerPreset.Default.RestartPreset;

    [Parameter]
    public SliderPreset? SliderPreset { get; set; } = TimerPreset.Default.SliderPreset;

    [Parameter]
    public SliderPreset? ResumeSliderPreset { get; set; } = TimerPreset.Default.ResumeSliderPreset;

    [Parameter]
    public TimerTexts? Texts { get; set; }

    [Parameter]
    public string? Label { get; set; } = TimerPreset.Default.Texts.Label;

    [Parameter]
    public string? PausedLabel { get; set; } = TimerPreset.Default.Texts.PausedLabel;

    [Parameter]
    public string? NotStartedLabel { get; set; } = TimerPreset.Default.Texts.NotStartedLabel;

    [Parameter]
    public string? CompletedLabel { get; set; } = TimerPreset.Default.Texts.CompletedLabel;

    [Parameter]
    public string? SliderText { get; set; } = TimerPreset.Default.Texts.SliderText;

    [Parameter]
    public string? ResumeSliderText { get; set; } = TimerPreset.Default.Texts.ResumeSliderText;

    [Parameter]
    public string? StartSliderText { get; set; } = TimerPreset.Default.Texts.StartSliderText;

    [Parameter]
    public string? RestartSliderText { get; set; } = TimerPreset.Default.Texts.RestartSliderText;

    [Parameter]
    public string? AdjustmentUnit { get; set; } = TimerPreset.Default.Texts.AdjustmentUnit;

    [Parameter]
    public TimeSpan? AdjustmentStep { get; set; } = TimerPreset.Default.AdjustmentStep;

    [Parameter]
    public string AriaLabel { get; set; } = TimerPreset.Default.Texts.AriaLabel;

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

    private TimerTexts _effectiveTexts = TimerPreset.Default.Texts;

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

    private string? CurrentSliderAriaLabel => State.Status switch
    {
        TimerStatus.NotStarted => _effectiveTexts.StartSliderAriaLabel,
        TimerStatus.Paused => _effectiveTexts.ResumeSliderAriaLabel,
        TimerStatus.Completed => _effectiveTexts.RestartSliderAriaLabel,
        _ => _effectiveTexts.SliderAriaLabel
    };

    private EventCallback CurrentSliderCallback => State.Status switch
    {
        TimerStatus.NotStarted => OnStartClicked,
        TimerStatus.Paused => OnResumeClicked,
        TimerStatus.Completed => OnRestartClicked,
        _ => OnSlideCompleted
    };

    private ButtonPreset CurrentControlPreset => State.Status switch
    {
        TimerStatus.Running => PauseControlPreset,
        TimerStatus.Paused => ResumeControlPreset,
        TimerStatus.Completed => RestartControlPreset,
        _ => StartControlPreset
    };

    private string ControlLabel => State.Status switch
    {
        TimerStatus.Running => _effectiveTexts.PauseAriaLabel,
        TimerStatus.Paused => _effectiveTexts.ResumeAriaLabel,
        TimerStatus.Completed => _effectiveTexts.RestartAriaLabel,
        _ => _effectiveTexts.StartAriaLabel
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
        ("--timer-width", EffectiveDimensions.Width is { } width ? BaseSizeMapper.GetCssValue(width) : "100%"),
        ("--timer-height", BaseSizeMapper.GetCssValue(EffectiveDimensions.Height)),
        ("--timer-radius", BaseRadiusMapper.GetCssValue(EffectiveDimensions.Radius)));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var effectivePreset = Preset;
        if (parameters.TryGetValue<TimerPreset?>(nameof(Preset), out var preset))
        {
            effectivePreset = preset;
            ApplyPreset(preset ?? TimerPreset.Default);
        }

        if (parameters.TryGetValue<TimerTexts?>(nameof(Texts), out var texts))
        {
            ApplyTexts(texts ?? (effectivePreset ?? TimerPreset.Default).Texts);
        }

        return base.SetParametersAsync(parameters);
    }

    private static string AdjustmentText(TimeSpan adjustment) =>
        adjustment.TotalSeconds.ToString("+0.###;−0.###;0", CultureInfo.InvariantCulture);

    private string FormatTime(TimeSpan? time)
    {
        if (time is null)
        {
            return _effectiveTexts.UnknownTime;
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
        StartControlPreset = preset.StartControlPreset;
        PauseControlPreset = preset.PauseControlPreset;
        ResumeControlPreset = preset.ResumeControlPreset;
        RestartControlPreset = preset.RestartControlPreset;
        AdjustmentPreset = preset.AdjustmentPreset;
        RestartPreset = preset.RestartPreset;
        SliderPreset = preset.SliderPreset;
        ResumeSliderPreset = preset.ResumeSliderPreset;
        Texts = null;
        ApplyTexts(preset.Texts);
        AdjustmentStep = preset.AdjustmentStep;
    }

    private void ApplyTexts(TimerTexts texts)
    {
        _effectiveTexts = texts;
        Label = texts.Label;
        PausedLabel = texts.PausedLabel;
        NotStartedLabel = texts.NotStartedLabel;
        CompletedLabel = texts.CompletedLabel;
        SliderText = texts.SliderText;
        ResumeSliderText = texts.ResumeSliderText;
        StartSliderText = texts.StartSliderText;
        RestartSliderText = texts.RestartSliderText;
        AdjustmentUnit = texts.AdjustmentUnit;
        AriaLabel = texts.AriaLabel;
    }
}
