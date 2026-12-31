using FluentAssertions;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.Tests.Models.Presets;

public class TimerPresetTests
{
    [Fact]
    public void NamedStatePresetsMatchEstablishedLayouts()
    {
        TimerPreset.NotStarted().LayoutPolicy.NotStarted.Should().Be(TimerStateLayout.NotStarted());
        TimerPreset.Running().LayoutPolicy.Running.Should().Be(TimerStateLayout.Running());
        TimerPreset.Paused().LayoutPolicy.Paused.Should().Be(TimerStateLayout.Paused());
        TimerPreset.Completed().LayoutPolicy.Completed.Should().Be(TimerStateLayout.Completed());
        TimerPreset.NotStarted().Should().Be(TimerPreset.WithAdjustments());
        TimerPreset.Running().Should().Be(TimerPreset.WithAdjustments());
        TimerPreset.Paused().Should().Be(TimerPreset.WithAdjustments());
        TimerPreset.Completed().Should().Be(TimerPreset.WithoutAdjustments());
    }

    [Fact]
    public void NamedLayoutPresetsRetainOtherStateLayoutsAndAcceptContent()
    {
        var texts = new TimerTexts { Label = "Chronomètre" };
        var baseline = TimerLayoutPolicy.Default;
        var start = TimerPreset.StartWithSlider(texts);
        var resume = TimerPreset.ResumeWithButton(texts);
        var restart = TimerPreset.RestartWithSlider(texts);
        var timeOnly = TimerPreset.RunningTimeOnly(texts);

        start.LayoutPolicy.Should().Be(baseline with { NotStarted = baseline.NotStarted with { Controls = TimerControlLayout.Slider } });
        resume.LayoutPolicy.Should().Be(baseline with { Paused = baseline.Paused with { Controls = TimerControlLayout.Button } });
        restart.LayoutPolicy.Should().Be(baseline with { Completed = baseline.Completed with { Controls = TimerControlLayout.Slider } });
        timeOnly.LayoutPolicy.Should().Be(baseline with
        {
            Running = new TimerStateLayout { ShowLabel = false, ShowProgress = false, Controls = TimerControlLayout.None }
        });
        new[] { start, resume, restart, timeOnly, TimerPreset.NotStarted(texts), TimerPreset.Running(texts),
            TimerPreset.Paused(texts), TimerPreset.Completed(texts) }.Should().OnlyContain(preset => preset.Texts == texts);
        TimerPreset.Default.Texts.Should().Be(new TimerTexts());
    }
}
