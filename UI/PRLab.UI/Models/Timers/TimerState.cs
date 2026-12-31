using PRLab.UI.Models.Enums.Timers;

namespace PRLab.UI.Models.Timers;

public sealed record TimerState
{
    public TimeSpan? Duration { get; init; }
    public TimeSpan ElapsedTime { get; init; }
    public TimeSpan? RemainingTime { get; init; }
    public double? Progress { get; init; }
    public TimerStatus Status { get; init; } = TimerStatus.NotStarted;

    public static TimerState NotStarted(TimeSpan? duration = null) => Create(TimerStatus.NotStarted, duration, TimeSpan.Zero);

    public static TimerState Running(TimeSpan? duration, TimeSpan elapsed) => Create(TimerStatus.Running, duration, elapsed);

    public static TimerState Paused(TimeSpan? duration, TimeSpan elapsed) => Create(TimerStatus.Paused, duration, elapsed);

    public static TimerState Completed(TimeSpan? duration, TimeSpan elapsed = default) =>
        Create(TimerStatus.Completed, duration, duration ?? elapsed);

    private static TimerState Create(TimerStatus status, TimeSpan? duration, TimeSpan elapsed)
    {
        if (duration is { } limit)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(limit, TimeSpan.Zero, nameof(duration));
        }

        var normalizedElapsed = elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
        if (duration is { } bounded && normalizedElapsed > bounded)
        {
            normalizedElapsed = bounded;
        }

        return new TimerState
        {
            Status = status,
            Duration = duration,
            ElapsedTime = normalizedElapsed,
            RemainingTime = duration - normalizedElapsed,
            Progress = duration is { } total ? 100d * normalizedElapsed.Ticks / total.Ticks : null
        };
    }
}
