using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Presets;

public sealed partial record ButtonPreset
{
    public static ButtonPreset Cancel(ButtonTexts? texts = null) =>
        SecondaryCompact(texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Cancel });

    public static ButtonPreset ViewWorkout(ButtonTexts? texts = null) =>
        Transparent(IconType.ArrowRight, texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.ViewWorkout });

    public static ButtonPreset BackToCurrentStep(ButtonTexts? texts = null) => Default with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.BackToCurrentStep },
        Icon = IconType.ArrowUp,
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceInverse, TextColor = SemanticColor.ForegroundInverse },
        Dimensions = Default.Dimensions with { Height = BaseSize.Size12, Width = BaseSize.Size56 },
        Typography = Default.Typography with { Size = TextSize.Small }
    };

    public static ButtonPreset Calendar(ButtonTexts? texts = null) =>
        IconOnly(IconType.Grid, texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.Calendar });

    public static ButtonPreset Close(ButtonTexts? texts = null)
    {
        var preset = IconOnly(IconType.Cross, texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.Close });
        return preset with
        {
            Dimensions = preset.Dimensions with { Height = BaseSize.Size8 }
        };
    }
}
