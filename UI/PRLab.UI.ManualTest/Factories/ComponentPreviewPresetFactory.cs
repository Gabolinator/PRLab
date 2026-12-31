using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.ManualTest.Factories;

internal static class ComponentPreviewPresetFactory
{
    public static ButtonPreset LocalizedButton() => ButtonPreset.Start(new ButtonTexts
    {
        Text = "Commencer la prochaine séance d’entraînement",
        Detail = "Entraînement du jour",
        AriaLabel = "Commencer la séance"
    });

    public static ButtonPreset ButtonContentPrecedence() => ButtonPreset.Start(new ButtonTexts
    {
        Text = "Commencer",
        Detail = "Aujourd’hui"
    });

    public static NumericStepperPreset CustomStepperSurface()
    {
        var preset = NumericStepperPreset.Repetitions();
        return preset with
        {
            Colors = preset.Colors with { BackgroundColor = SemanticColor.PrimarySubtle },
            InputColors = preset.InputColors with { BackgroundColor = SemanticColor.Surface },
            ButtonColors = preset.ButtonColors with { BackgroundColor = SemanticColor.Primary, BorderColor = null },
            ControlDimensions = preset.ControlDimensions with { Radius = BaseRadius.Radius4 }
        };
    }

    public static NumericStepperPreset LocalizedStepper() => NumericStepperPreset.Repetitions(new NumericStepperTexts
    {
        Label = "Nombre de répétitions à effectuer",
        DecreaseAriaLabelFormat = "Diminuer : {0}",
        IncreaseAriaLabelFormat = "Augmenter : {0}",
        InputAriaLabel = "Nombre de répétitions"
    });

    public static SliderPreset LocalizedSlider() => SliderPreset.Progression() with
    {
        Label = "Glisser pour terminer la série d’exercices",
        AriaLabel = "Terminer la série"
    };

    public static ProgressBarPreset LocalizedProgress() => ProgressBarPreset.Default with
    {
        AriaLabel = "Progression de la séance"
    };
}
