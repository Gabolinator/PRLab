using PRLab.UI.Models.Content;
using PRLab.UI.Content;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class TimerPage
{
    private enum PreviewPreset
    {
        WithAdjustments,
        WithoutAdjustments,
        WithoutCompletionSlider,
        LightPausedText,
        StartWithSlider,
        ResumeWithButton
    }

    private static TimerTexts FrenchTexts { get; } = new()
    {
        Label = "TEMPS DE RÉCUPÉRATION",
        PausedLabel = "EN PAUSE",
        NotStartedLabel = "PRÊT",
        CompletedLabel = "TERMINÉ",
        SliderText = "Glisser pour terminer le temps de récupération",
        ResumeSliderText = "Glisser pour reprendre le chronomètre",
        StartSliderText = "Glisser pour démarrer",
        RestartSliderText = "Glisser pour recommencer",
        AdjustmentUnit = "s",
        AriaLabel = "Chronomètre",
        PauseAriaLabel = "Mettre le chronomètre en pause",
        ResumeAriaLabel = "Reprendre le chronomètre",
        RestartAriaLabel = "Redémarrer le chronomètre",
        StartAriaLabel = "Démarrer le chronomètre",
        DecreaseAriaLabel = "Réduire le temps",
        IncreaseAriaLabel = "Augmenter le temps",
        ProgressAriaLabel = "Progression du chronomètre",
        UnknownTime = "—"
    };

    private TimerStatus Status { get; set; } = TimerStatus.Running;
    private TimerDisplayMode DisplayMode { get; set; } = TimerDisplayMode.Countdown;
    private ProgressDirection Direction { get; set; } = ProgressDirection.Increasing;
    private PreviewPreset SelectedPreset { get; set; }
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

    private TimerPreset VisualPreset => SelectedPreset switch
    {
        PreviewPreset.WithoutAdjustments => TimerPreset.WithoutAdjustments(),
        PreviewPreset.WithoutCompletionSlider => TimerPreset.WithoutCompletionSlider(),
        PreviewPreset.LightPausedText => TimerPreset.LightPausedText(),
        PreviewPreset.StartWithSlider => TimerPreset.StartWithSlider(),
        PreviewPreset.ResumeWithButton => TimerPreset.ResumeWithButton(),
        _ => TimerPreset.WithAdjustments()
    };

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

    private TimerState PreviewState => CreateState(Status, ElapsedSeconds, Bounded ? Math.Max(1, DurationSeconds) : null);

    private static TimerState ReadyState => CreateState(TimerStatus.NotStarted, 0, 120);
    private static TimerState RunningState => CreateState(TimerStatus.Running, 36, 120);
    private static TimerState PausedState => CreateState(TimerStatus.Paused, 42, 60);
    private static TimerState CompletedState => CreateState(TimerStatus.Completed, 120, 120);
    private static TimerState UnlimitedState => CreateState(TimerStatus.Running, 42, null);

    private static TimerState CreateState(TimerStatus status, int elapsed, int? duration)
    {
        var elapsedSeconds = status == TimerStatus.NotStarted ? 0 : Math.Max(0, elapsed);
        if (duration is { } limit)
        {
            elapsedSeconds = status == TimerStatus.Completed ? limit : Math.Min(elapsedSeconds, limit);
        }

        return new TimerState
        {
            Status = status,
            Duration = duration is { } total ? TimeSpan.FromSeconds(total) : null,
            ElapsedTime = TimeSpan.FromSeconds(elapsedSeconds),
            RemainingTime = duration is { } bounded ? TimeSpan.FromSeconds(bounded - elapsedSeconds) : null,
            Progress = duration is { } length ? 100d * elapsedSeconds / length : null
        };
    }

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
