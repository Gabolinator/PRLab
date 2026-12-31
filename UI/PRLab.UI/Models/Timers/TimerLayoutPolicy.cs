using PRLab.UI.Models.Enums.Timers;

namespace PRLab.UI.Models.Timers;

public sealed record TimerLayoutPolicy
{
    public TimerStateLayout NotStarted { get; init; } = new()
    {
        ShowAdjustments = true
    };

    public TimerStateLayout Running { get; init; } = new()
    {
        ShowAdjustments = true,
        ShowRestart = true,
        Controls = TimerControlLayout.ButtonAndSlider
    };

    public TimerStateLayout Paused { get; init; } = new()
    {
        ShowRestart = true,
        Controls = TimerControlLayout.Slider
    };

    public TimerStateLayout Completed { get; init; } = new();

    public static TimerLayoutPolicy Default { get; } = new();

    public TimerStateLayout GetLayout(TimerStatus status) => status switch
    {
        TimerStatus.NotStarted => NotStarted,
        TimerStatus.Running => Running,
        TimerStatus.Paused => Paused,
        TimerStatus.Completed => Completed,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown timer status.")
    };
}
