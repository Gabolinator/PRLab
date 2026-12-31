using PRLab.UI.ManualTest.Factories;
using PRLab.UI.Content;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class TimerPage
{
    private TimerStatus Status { get; set; } = TimerStatus.Running;
    private TimerDisplayMode DisplayMode { get; set; } = TimerDisplayMode.Countdown;
    private ProgressDirection Direction { get; set; } = ProgressDirection.Increasing;
    private string _selectedPreset = "With adjustments";
    private string SelectedPreset
    {
        get => _selectedPreset;
        set
        {
            _selectedPreset = value;
            Label = VisualPreset.Texts.Label ?? string.Empty;
            SliderText = VisualPreset.Texts.SliderText ?? string.Empty;
        }
    }
    private string Label { get; set; } = UIDefaultTexts.Timer.Label;
    private string SliderText { get; set; } = UIDefaultTexts.Timer.SlideToComplete;
    private int StepSeconds { get; set; } = 10;
    private int DurationSeconds { get; set; } = 120;
    private int ElapsedSeconds { get; set; } = 36;
    private bool Bounded { get; set; } = true;
    private string LastAction { get; set; } = "None";
    private bool OverrideLayout { get; set; }
    private TimerControlLayout SelectedControls { get; set; } = TimerControlLayout.ButtonAndSlider;
    private bool ShowLabel { get; set; } = true;
    private bool ShowAdjustments { get; set; } = true;
    private bool ShowProgress { get; set; } = true;
    private bool ShowRestart { get; set; } = true;

    private int ElapsedLimit => Bounded ? Math.Max(1, DurationSeconds) : Math.Max(300, ElapsedSeconds);

    private TimerPreset VisualPreset => TimerPreviewPresetFactory.Presets[SelectedPreset];

    private TimerLayoutPolicy? PreviewLayoutPolicy
    {
        get
        {
            if (!OverrideLayout)
            {
                return null;
            }

            var policy = VisualPreset.LayoutPolicy;
            var layout = new TimerStateLayout
            {
                ShowLabel = ShowLabel,
                ShowAdjustments = ShowAdjustments,
                ShowProgress = ShowProgress,
                ShowRestart = ShowRestart,
                Controls = SelectedControls
            };

            return Status switch
            {
                TimerStatus.NotStarted => policy with { NotStarted = layout },
                TimerStatus.Running => policy with { Running = layout },
                TimerStatus.Paused => policy with { Paused = layout },
                TimerStatus.Completed => policy with { Completed = layout },
                _ => policy
            };
        }
    }

    private TimeSpan? PreviewAdjustmentStep => VisualPreset.AdjustmentStep is not null && StepSeconds > 0
        ? TimeSpan.FromSeconds(StepSeconds)
        : null;

    private TimerState PreviewState
    {
        get
        {
            var duration = Bounded ? TimeSpan.FromSeconds(Math.Max(1, DurationSeconds)) : (TimeSpan?)null;
            var elapsed = TimeSpan.FromSeconds(ElapsedSeconds);

            return Status switch
            {
                TimerStatus.NotStarted => TimerState.NotStarted(duration),
                TimerStatus.Running => TimerState.Running(duration, elapsed),
                TimerStatus.Paused => TimerState.Paused(duration, elapsed),
                TimerStatus.Completed => TimerState.Completed(duration, elapsed),
                _ => throw new ArgumentOutOfRangeException(nameof(Status))
            };
        }
    }

    private static TimerState ReadyState => TimerState.NotStarted(TimeSpan.FromSeconds(120));
    private static TimerState RunningState => TimerState.Running(TimeSpan.FromSeconds(120), TimeSpan.FromSeconds(36));
    private static TimerState PausedState => TimerState.Paused(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(42));
    private static TimerState CompletedState => TimerState.Completed(TimeSpan.FromSeconds(120));
    private static TimerState UnlimitedState => TimerState.Running(null, TimeSpan.FromSeconds(42));

    private void Start()
    {
        Status = TimerStatus.Running;
        ElapsedSeconds = 0;
        LastAction = "Start";
    }

    private void Pause()
    {
        Status = TimerStatus.Paused;
        LastAction = "Pause";
    }

    private void Resume()
    {
        Status = TimerStatus.Running;
        LastAction = "Resume";
    }

    private void Restart()
    {
        Status = TimerStatus.Running;
        ElapsedSeconds = 0;
        LastAction = "Restart";
    }

    private void RecordRestart() => LastAction = "Restart example";

    private void AdjustTime(TimeSpan delta)
    {
        var seconds = (int)delta.TotalSeconds;
        if (Bounded)
        {
            DurationSeconds = Math.Max(Math.Max(1, ElapsedSeconds), DurationSeconds + seconds);
        }
        else
        {
            ElapsedSeconds = Math.Max(0, ElapsedSeconds + seconds);
        }

        LastAction = $"Adjust {seconds:+0;-0;0} seconds";
    }

    private void Complete()
    {
        Status = TimerStatus.Completed;
        LastAction = "Complete slide";
    }
}
