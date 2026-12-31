using PRLab.UI.Models.Enums.Timers;

namespace PRLab.UI.Models.Timers;

public sealed record TimerStateLayout
{
    public bool ShowLabel { get; init; } = true;
    public bool ShowAdjustments { get; init; }
    public bool ShowProgress { get; init; } = true;
    public bool ShowRestart { get; init; }
    public TimerControlLayout Controls { get; init; } = TimerControlLayout.Button;

    public static TimerStateLayout NotStarted() => new() { ShowAdjustments = true };

    public static TimerStateLayout Running() => new()
    {
        ShowAdjustments = true,
        ShowRestart = true,
        Controls = TimerControlLayout.ButtonAndSlider
    };

    public static TimerStateLayout Paused() => new()
    {
        ShowRestart = true,
        Controls = TimerControlLayout.Slider
    };

    public static TimerStateLayout Completed() => new();
}
