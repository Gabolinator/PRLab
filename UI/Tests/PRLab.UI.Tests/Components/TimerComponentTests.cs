using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.Tests.Components;

public class TimerComponentTests : BunitContext
{
    public TimerComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./_content/PRLab.UI/js/slider.js");
    }

    private static TimerState RunningState => TimerState.Running(TimeSpan.FromSeconds(120), TimeSpan.FromSeconds(36));

    [Theory]
    [InlineData(TimerDisplayMode.Countdown, ProgressDirection.Increasing, "01:24", 30)]
    [InlineData(TimerDisplayMode.Countdown, ProgressDirection.Decreasing, "01:24", 70)]
    [InlineData(TimerDisplayMode.CountUp, ProgressDirection.Increasing, "00:36", 30)]
    [InlineData(TimerDisplayMode.CountUp, ProgressDirection.Decreasing, "00:36", 70)]
    public void TimeDisplayAndProgressDirectionAreIndependent(
        TimerDisplayMode displayMode,
        ProgressDirection direction,
        string expectedTime,
        double expectedProgress)
    {
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, RunningState)
            .Add(timer => timer.DisplayMode, displayMode)
            .Add(timer => timer.ProgressDirection, direction));

        component.Find("[role=timer]").TextContent.Should().Be(expectedTime);
        component.FindComponent<ProgressBarComponent>().Instance.Value.Should().Be(expectedProgress);
    }

    [Fact]
    public async Task StartAndRestartSlidersDispatchTheirStateActions()
    {
        var starts = 0;
        var restarts = 0;
        var completed = 0;
        var policy = TimerPreset.StartWithSlider().LayoutPolicy with
        {
            Completed = TimerLayoutPolicy.Default.Completed with { Controls = TimerControlLayout.Slider }
        };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, RunningState with { Status = TimerStatus.NotStarted })
            .Add(timer => timer.StartSliderText, "Begin")
            .Add(timer => timer.LayoutPolicy, policy)
            .Add(timer => timer.OnStartClicked, () => starts++)
            .Add(timer => timer.OnRestartClicked, () => restarts++)
            .Add(timer => timer.OnSlideCompleted, () => completed++));

        var startSlider = component.FindComponent<SliderComponent>().Instance;
        startSlider.Label.Should().Be("Begin");
        component.FindAll(".timer-controls > button").Should().BeEmpty();
        await component.InvokeAsync(startSlider.CompleteSlideAsync);

        component.Render(parameters => parameters.Add(timer => timer.State, RunningState with { Status = TimerStatus.Completed }));
        var restartSlider = component.FindComponent<SliderComponent>().Instance;
        restartSlider.Should().NotBeSameAs(startSlider);
        restartSlider.Label.Should().Be("Slide to restart");
        await component.InvokeAsync(restartSlider.CompleteSlideAsync);

        starts.Should().Be(1);
        restarts.Should().Be(1);
        completed.Should().Be(0);
        component.Instance.State.Status.Should().Be(TimerStatus.Completed);
    }

    [Fact]
    public async Task PausedLayoutCanUseBothControlsAndDispatchResumeFromEither()
    {
        var resumes = 0;
        var policy = TimerLayoutPolicy.Default with
        {
            Paused = TimerLayoutPolicy.Default.Paused with { Controls = TimerControlLayout.ButtonAndSlider }
        };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.Preset, TimerPreset.ResumeWithButton())
            .Add(timer => timer.LayoutPolicy, policy)
            .Add(timer => timer.State, RunningState with { Status = TimerStatus.Paused })
            .Add(timer => timer.OnResumeClicked, () => resumes++));

        component.Find("button[aria-label='Resume timer']").Click();
        await component.InvokeAsync(component.FindComponent<SliderComponent>().Instance.CompleteSlideAsync);
        resumes.Should().Be(2);

        component.Render(parameters => parameters.Add(timer => timer.LayoutPolicy, null));
        component.Find("button[aria-label='Resume timer']").Should().NotBeNull();
        component.FindComponents<SliderComponent>().Should().BeEmpty();
    }

    [Fact]
    public void LayoutPolicyControlsVisibilityIndependentlyOfStatusAndPreset()
    {
        var policy = TimerLayoutPolicy.Default with
        {
            Running = new TimerStateLayout
            {
                ShowLabel = false,
                ShowAdjustments = false,
                ShowProgress = false,
                ShowRestart = false,
                Controls = TimerControlLayout.None
            },
            Paused = new TimerStateLayout
            {
                ShowAdjustments = true,
                ShowRestart = true,
                Controls = TimerControlLayout.Button
            }
        };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.LayoutPolicy, policy)
            .Add(timer => timer.Preset, TimerPreset.WithoutAdjustments())
            .Add(timer => timer.State, RunningState)
            .Add(timer => timer.OnRestartClicked, () => { }));

        component.Find(".timer-header").TextContent.Should().BeEmpty();
        component.FindComponents<ProgressBarComponent>().Should().BeEmpty();
        component.FindComponents<SliderComponent>().Should().BeEmpty();
        component.FindAll("button").Should().BeEmpty();
        component.Find("[role=timer]").TextContent.Should().Be("01:24");

        component.Render(parameters => parameters.Add(timer => timer.State, RunningState with { Status = TimerStatus.Paused }));
        component.Find(".timer-header").TextContent.Should().Contain("PAUSED");
        component.FindComponents<ProgressBarComponent>().Should().HaveCount(1);
        component.FindComponents<ButtonComponent<TimeSpan>>().Should().HaveCount(2);
        component.Find("button[aria-label='Restart timer']").Should().NotBeNull();
        component.Find("button[aria-label='Resume timer']").Should().NotBeNull();
        component.FindComponents<SliderComponent>().Should().BeEmpty();
        TimerLayoutPolicy.Default.Running.Controls.Should().Be(TimerControlLayout.ButtonAndSlider);
    }

    [Fact]
    public void UnlimitedTimerDisplaysHoursAndOmitsProgress()
    {
        var state = new TimerState
        {
            ElapsedTime = TimeSpan.FromHours(25) + TimeSpan.FromSeconds(62),
            Status = TimerStatus.Running
        };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, state)
            .Add(timer => timer.DisplayMode, TimerDisplayMode.CountUp)
            .Add(timer => timer.ProgressDirection, ProgressDirection.Decreasing)
            .Add(timer => timer.Preset, TimerPreset.WithoutAdjustments()));

        component.Find("[role=timer]").TextContent.Should().Be("25:01:02");
        component.FindComponents<ProgressBarComponent>().Should().BeEmpty();
    }

    [Fact]
    public async Task RunningControlsDispatchCallbacksWithoutChangingExternalState()
    {
        var paused = 0;
        var restarted = 0;
        var completed = 0;
        var adjustments = new List<TimeSpan>();
        var state = RunningState;

        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, state)
            .Add(timer => timer.AdjustmentStep, TimeSpan.FromSeconds(15))
            .Add(timer => timer.OnPauseClicked, () => paused++)
            .Add(timer => timer.OnRestartClicked, () => restarted++)
            .Add(timer => timer.OnTimeAdjustment, delta => adjustments.Add(delta))
            .Add(timer => timer.OnSlideCompleted, () => completed++));

        component.Find("button[aria-label='Decrease timer']").Click();
        component.Find("button[aria-label='Increase timer']").Click();
        component.Find("button[aria-label='Pause timer']").Click();
        component.Find("button[aria-label='Restart timer']").Click();
        await component.InvokeAsync(component.FindComponent<SliderComponent>().Instance.CompleteSlideAsync);

        adjustments.Should().Equal(TimeSpan.FromSeconds(-15), TimeSpan.FromSeconds(15));
        paused.Should().Be(1);
        restarted.Should().Be(1);
        completed.Should().Be(1);
        component.Instance.State.Should().BeSameAs(state);
        component.Find("[role=timer]").TextContent.Should().Be("01:24");
    }

    [Fact]
    public async Task PausedSliderSendsResumeCallbackAndUsesPausedAppearance()
    {
        var resumed = 0;
        var completed = 0;
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, RunningState with { Status = TimerStatus.Paused })
            .Add(timer => timer.ResumeSliderText, "Continue timer")
            .Add(timer => timer.OnResumeClicked, () => resumed++)
            .Add(timer => timer.OnSlideCompleted, () => completed++));

        component.Find(".timer-header").TextContent.Should().Contain("PAUSED");
        component.FindComponent<ProgressBarComponent>().Instance.ProgressColor.Should().Be((ColorToken)SemanticColor.Warning);
        component.FindComponents<ButtonComponent<TimeSpan>>().Should().BeEmpty();
        var slider = component.FindComponent<SliderComponent>().Instance;
        slider.Label.Should().Be("Continue timer");
        await component.InvokeAsync(slider.CompleteSlideAsync);

        resumed.Should().Be(1);
        completed.Should().Be(0);
        component.Instance.State.Status.Should().Be(TimerStatus.Paused);
    }

    [Fact]
    public void TemporaryNotStartedAndCompletedStatesDispatchStartAndRestart()
    {
        var starts = 0;
        var restarts = 0;
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, RunningState with { Status = TimerStatus.NotStarted })
            .Add(timer => timer.OnStartClicked, () => starts++)
            .Add(timer => timer.OnRestartClicked, () => restarts++));

        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(IconType.Play);
        component.Find("button[aria-label='Start timer']").Click();
        starts.Should().Be(1);

        component.Render(parameters => parameters.Add(timer => timer.State, RunningState with { Status = TimerStatus.Completed }));
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(IconType.CircularArrowClockwise);
        component.Find("button[aria-label='Restart timer']").Click();
        restarts.Should().Be(1);
        component.FindComponents<SliderComponent>().Should().BeEmpty();
    }

    [Fact]
    public void StateControlPresetsIndependentlyConfigureButtonsAndDispatchStateCallbacks()
    {
        var baseline = TimerPreset.ResumeWithButton();
        var preset = baseline with
        {
            StartControlPreset = baseline.StartControlPreset with { BackgroundColor = SemanticColor.Primary, IconColor = SemanticColor.OnPrimary },
            PauseControlPreset = baseline.PauseControlPreset with { BackgroundColor = SemanticColor.Warning, IconColor = SemanticColor.OnWarning },
            ResumeControlPreset = baseline.ResumeControlPreset with { BackgroundColor = SemanticColor.SurfaceNeutral, IconColor = SemanticColor.OnSurfaceNeutral },
            RestartControlPreset = baseline.RestartControlPreset with { BackgroundColor = SemanticColor.Error, IconColor = SemanticColor.OnError },
            RestartPreset = baseline.RestartPreset with { BackgroundColor = SemanticColor.Surface }
        };
        var actions = new List<TimerStatus>();
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.State, RunningState)
            .Add(timer => timer.OnStartClicked, () => actions.Add(TimerStatus.NotStarted))
            .Add(timer => timer.OnPauseClicked, () => actions.Add(TimerStatus.Running))
            .Add(timer => timer.OnResumeClicked, () => actions.Add(TimerStatus.Paused))
            .Add(timer => timer.OnRestartClicked, () => actions.Add(TimerStatus.Completed)));

        var expectedControls = new[]
        {
            (TimerStatus.NotStarted, IconType.Play, "Start timer", SemanticColor.Primary, SemanticColor.OnPrimary),
            (TimerStatus.Running, IconType.Pause, "Pause timer", SemanticColor.Warning, SemanticColor.OnWarning),
            (TimerStatus.Paused, IconType.Play, "Resume timer", SemanticColor.SurfaceNeutral, SemanticColor.OnSurfaceNeutral),
            (TimerStatus.Completed, IconType.CircularArrowClockwise, "Restart timer", SemanticColor.Error, SemanticColor.OnError)
        };

        foreach (var (status, icon, label, backgroundColor, iconColor) in expectedControls)
        {
            var state = RunningState with { Status = status };
            component.Render(parameters => parameters.Add(timer => timer.State, state));

            var control = component.FindComponents<ButtonComponent<object>>()
                .Single(button => button.Instance.AriaLabel == label);
            control.Instance.Icon.Should().Be(icon);
            control.Instance.BackgroundColor.Should().Be((ColorToken)backgroundColor);
            control.Instance.IconColor.Should().Be((ColorToken)iconColor);
            component.Find(".timer-controls > button").Click();
            component.Instance.State.Should().BeSameAs(state);

            if (status == TimerStatus.Running)
            {
                component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be((ColorToken)SemanticColor.Surface);
                component.Find(".timer-restart button").GetAttribute("aria-label").Should().Be("Restart timer");
            }
        }

        actions.Should().Equal(expectedControls.Select(control => control.Item1));
        baseline.StartControlPreset.BackgroundColor.Should().Be(TimerPreset.Default.StartControlPreset.BackgroundColor);
    }

    [Fact]
    public void IndividualControlOverridesTakePrecedenceAndResetWithPreset()
    {
        var baseline = TimerPreset.Default;
        var preset = baseline with { StartControlPreset = baseline.StartControlPreset with { BackgroundColor = SemanticColor.Primary } };
        var individual = baseline.StartControlPreset with { BackgroundColor = null, IconColor = SemanticColor.Warning };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.StartControlPreset, individual)
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.State, RunningState with { Status = TimerStatus.NotStarted }));

        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().BeNull();
        component.FindComponent<ButtonComponent<object>>().Instance.IconColor.Should().Be((ColorToken)SemanticColor.Warning);

        component.Render(parameters => parameters.Add(timer => timer.State, RunningState));
        component.FindComponents<ButtonComponent<object>>().Single(button => button.Instance.AriaLabel == "Pause timer")
            .Instance.BackgroundColor.Should().Be(preset.PauseControlPreset.BackgroundColor);

        component.Render(parameters => parameters
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.State, RunningState with { Status = TimerStatus.NotStarted }));
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be((ColorToken)SemanticColor.Primary);
        component.FindComponent<ButtonComponent<object>>().Instance.IconColor.Should().Be(preset.StartControlPreset.IconColor);
    }

    [Fact]
    public void ExplicitVisualOverridesWinOverPresetIncludingNulls()
    {
        var preset = TimerPreset.WithAdjustments();
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.SliderPreset, null)
            .Add(timer => timer.ProgressPreset, null)
            .Add(timer => timer.AdjustmentStep, null)
            .Add(timer => timer.Label, null)
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.State, RunningState)
            .Add(timer => timer.Colors, preset.Colors with { BackgroundColor = null, TextColor = SemanticColor.Foreground })
            .Add(timer => timer.TimeTypography, preset.TimeTypography with { Size = TextSize.Size5XL }));

        component.Find(".prlab-timer").GetAttribute("style").Should().Contain("--timer-background: transparent");
        component.FindComponents<ProgressBarComponent>().Should().BeEmpty();
        component.FindComponents<SliderComponent>().Should().BeEmpty();
        component.FindComponents<ButtonComponent<TimeSpan>>().Should().BeEmpty();
        component.FindComponent<TextComponent>().Instance.Size.Should().Be(TextSize.Size5XL);
        component.FindComponent<TextComponent>().Instance.Color.Should().Be((ColorToken)SemanticColor.Foreground);

        component.Render(parameters => parameters.Add(timer => timer.Preset, preset));
        component.FindComponents<SliderComponent>().Should().HaveCount(1);
        component.FindComponents<ProgressBarComponent>().Should().HaveCount(1);
        component.FindComponents<ButtonComponent<TimeSpan>>().Should().HaveCount(2);
        preset.Colors.BackgroundColor.Should().Be((ColorToken)SemanticColor.SurfaceInverse);
    }
}
