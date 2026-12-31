using FluentAssertions;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.Tests.Models.Timers;

public class TimerStateTests
{
    [Fact]
    public void BoundedStatesCalculateElapsedRemainingAndProgress()
    {
        var duration = TimeSpan.FromSeconds(120);
        var elapsed = TimeSpan.FromSeconds(36);

        TimerState.NotStarted(duration).Should().Be(new TimerState
        {
            Duration = duration,
            RemainingTime = duration,
            Progress = 0
        });
        TimerState.Running(duration, elapsed).Should().Be(new TimerState
        {
            Duration = duration,
            ElapsedTime = elapsed,
            RemainingTime = TimeSpan.FromSeconds(84),
            Progress = 30,
            Status = TimerStatus.Running
        });
        TimerState.Paused(duration, elapsed).Should().Be(TimerState.Running(duration, elapsed) with { Status = TimerStatus.Paused });
        TimerState.Completed(duration).Should().Be(new TimerState
        {
            Duration = duration,
            ElapsedTime = duration,
            RemainingTime = TimeSpan.Zero,
            Progress = 100,
            Status = TimerStatus.Completed
        });
    }

    [Fact]
    public void ElapsedTimeIsClampedWithoutChangingTheRequestedState()
    {
        var duration = TimeSpan.FromSeconds(60);

        TimerState.Running(duration, TimeSpan.FromSeconds(-3)).ElapsedTime.Should().Be(TimeSpan.Zero);
        var paused = TimerState.Paused(duration, TimeSpan.FromSeconds(90));
        paused.Status.Should().Be(TimerStatus.Paused);
        paused.ElapsedTime.Should().Be(duration);
        paused.RemainingTime.Should().Be(TimeSpan.Zero);
        paused.Progress.Should().Be(100);
    }

    [Fact]
    public void UnboundedTimersKeepElapsedTimeAndOmitRemainingTimeAndProgress()
    {
        var elapsed = TimeSpan.FromSeconds(42);
        TimerState.NotStarted().Should().Be(new TimerState());
        TimerState.Running(null, elapsed).Should().Be(new TimerState { Status = TimerStatus.Running, ElapsedTime = elapsed });
        TimerState.Paused(null, elapsed).Should().Be(new TimerState { Status = TimerStatus.Paused, ElapsedTime = elapsed });
        TimerState.Completed(null, elapsed).Should().Be(new TimerState { Status = TimerStatus.Completed, ElapsedTime = elapsed });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveBoundedDurationsAreRejected(int seconds)
    {
        Action create = () => TimerState.Running(TimeSpan.FromSeconds(seconds), TimeSpan.Zero);
        create.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("duration");
    }
}
