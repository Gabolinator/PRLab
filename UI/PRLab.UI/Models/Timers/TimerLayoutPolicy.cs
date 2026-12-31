using PRLab.UI.Models.Enums.Timers;

namespace PRLab.UI.Models.Timers;

public sealed record TimerLayoutPolicy
{
    public TimerStateLayout NotStarted { get; init; } = TimerStateLayout.NotStarted();
    public TimerStateLayout Running { get; init; } = TimerStateLayout.Running();
    public TimerStateLayout Paused { get; init; } = TimerStateLayout.Paused();
    public TimerStateLayout Completed { get; init; } = TimerStateLayout.Completed();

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
