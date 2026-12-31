using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Presets;

public sealed partial record ButtonPreset
{
    public static ButtonPreset WorkoutAction() => WorkoutAction(null);

    public static ButtonPreset WorkoutAction(IconType? icon = null, ButtonTexts? texts = null)
    {
        var preset = SecondaryCompact(texts);
        return preset with
        {
            Icon = icon,
            Typography = preset.Typography with { Size = TextSize.Small }
        };
    }

    public static ButtonPreset LogResults(ButtonTexts? texts = null) =>
        WorkoutAction(IconType.Clipboard, texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.LogResults });

    public static ButtonPreset AdjustLoad(ButtonTexts? texts = null) =>
        WorkoutAction(IconType.Dumbbell, texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.AdjustLoad });

    public static ButtonPreset AdjustRest(ButtonTexts? texts = null) =>
        WorkoutAction(IconType.Clock, texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.AdjustRest });

    public static ButtonPreset SkipSet(ButtonTexts? texts = null) =>
        DestructiveOutline(texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.SkipSet });

    public static ButtonPreset Overview(ButtonTexts? texts = null) =>
        WorkoutAction(IconType.Document, texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Overview });

    public static ButtonPreset OutlineOverview(ButtonTexts? texts = null) =>
        Outline(texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Overview });
}
