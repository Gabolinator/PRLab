using PRLab.UI.Content;

namespace PRLab.UI.Models.Content;

public sealed record TimerTexts
{
    public string? Label { get; init; } = UIDefaultTexts.Timer.Label;
    public string? PausedLabel { get; init; } = UIDefaultTexts.Timer.Paused;
    public string? NotStartedLabel { get; init; } = UIDefaultTexts.Timer.Ready;
    public string? CompletedLabel { get; init; } = UIDefaultTexts.Timer.Completed;
    public string? SliderText { get; init; } = UIDefaultTexts.Timer.SlideToComplete;
    public string? ResumeSliderText { get; init; } = UIDefaultTexts.Timer.SlideToResume;
    public string? StartSliderText { get; init; } = UIDefaultTexts.Timer.SlideToStart;
    public string? RestartSliderText { get; init; } = UIDefaultTexts.Timer.SlideToRestart;
    public string? AdjustmentUnit { get; init; } = UIDefaultTexts.Units.Seconds;
    public string AriaLabel { get; init; } = UIDefaultTexts.Timer.AriaLabel;
    public string PauseAriaLabel { get; init; } = UIDefaultTexts.Timer.PauseTimer;
    public string ResumeAriaLabel { get; init; } = UIDefaultTexts.Timer.ResumeTimer;
    public string RestartAriaLabel { get; init; } = UIDefaultTexts.Timer.RestartTimer;
    public string StartAriaLabel { get; init; } = UIDefaultTexts.Timer.StartTimer;
    public string DecreaseAriaLabel { get; init; } = UIDefaultTexts.Timer.DecreaseTimer;
    public string IncreaseAriaLabel { get; init; } = UIDefaultTexts.Timer.IncreaseTimer;
    public string ProgressAriaLabel { get; init; } = UIDefaultTexts.Timer.Progress;
    public string? SliderAriaLabel { get; init; }
    public string? ResumeSliderAriaLabel { get; init; }
    public string? StartSliderAriaLabel { get; init; }
    public string? RestartSliderAriaLabel { get; init; }
    public string UnknownTime { get; init; } = UIDefaultTexts.Timer.UnknownTime;
}
