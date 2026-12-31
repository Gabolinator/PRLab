using System.Collections.ObjectModel;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.ManualTest.Factories;

internal static class TimerPreviewPresetFactory
{
    public static TimerTexts FrenchTexts { get; } = new()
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

    public static IReadOnlyDictionary<string, TimerPreset> Presets { get; } =
        new ReadOnlyDictionary<string, TimerPreset>(new Dictionary<string, TimerPreset>
        {
            ["Default"] = TimerPreset.Default,
            ["Not started"] = TimerPreset.NotStarted(),
            ["Running"] = TimerPreset.Running(),
            ["Paused"] = TimerPreset.Paused(),
            ["Completed"] = TimerPreset.Completed(),
            ["With adjustments"] = TimerPreset.WithAdjustments(),
            ["Without adjustments"] = TimerPreset.WithoutAdjustments(),
            ["Without completion slider"] = TimerPreset.WithoutCompletionSlider(),
            ["Start with slider"] = TimerPreset.StartWithSlider(),
            ["Resume with button"] = TimerPreset.ResumeWithButton(),
            ["Restart with slider"] = TimerPreset.RestartWithSlider(),
            ["Time display only"] = TimerPreset.RunningTimeOnly(),
            ["Paused with light text"] = TimerPreset.LightPausedText(),
            ["State-specific control colors"] = StateControlColors(),
            ["Custom typography and colors"] = CustomTypography(),
            ["French content"] = LocalizedFrench()
        });

    public static TimerPreset CustomTypography()
    {
        var preset = TimerPreset.WithoutAdjustments();
        return preset with
        {
            Colors = preset.Colors with
            {
                BackgroundColor = SemanticColor.Surface,
                TextColor = SemanticColor.Foreground,
                DetailColor = SemanticColor.ForegroundMuted
            },
            TimeTypography = preset.TimeTypography with { Size = TextSize.Size5XL, Weight = TextWeight.Bold },
            SliderPreset = null,
            ProgressPreset = null
        };
    }

    public static TimerPreset LocalizedFrench() => TimerPreset.Running(FrenchTexts);

    public static TimerPreset StateControlColors()
    {
        var preset = TimerPreset.ResumeWithButton();
        return preset with
        {
            StartControlPreset = preset.StartControlPreset with
            {
                BackgroundColor = SemanticColor.Primary,
                IconColor = SemanticColor.OnPrimary
            },
            PauseControlPreset = preset.PauseControlPreset with
            {
                BackgroundColor = SemanticColor.Warning,
                IconColor = SemanticColor.OnWarning
            },
            ResumeControlPreset = preset.ResumeControlPreset with
            {
                BackgroundColor = SemanticColor.SurfaceNeutral,
                IconColor = SemanticColor.OnSurfaceNeutral
            },
            RestartControlPreset = preset.RestartControlPreset with
            {
                BackgroundColor = SemanticColor.Error,
                IconColor = SemanticColor.OnError
            }
        };
    }
}
