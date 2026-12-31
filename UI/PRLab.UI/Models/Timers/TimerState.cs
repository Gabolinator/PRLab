using PRLab.UI.Models.Enums.Timers;

namespace PRLab.UI.Models.Timers;

public sealed record TimerState
{
    public TimeSpan? Duration { get; init; }
    public TimeSpan ElapsedTime { get; init; }
    public TimeSpan? RemainingTime { get; init; }
    public double? Progress { get; init; }
    public TimerStatus Status { get; init; } = TimerStatus.NotStarted;
}
