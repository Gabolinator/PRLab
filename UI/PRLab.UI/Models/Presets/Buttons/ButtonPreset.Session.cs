using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Presets;

public sealed partial record ButtonPreset
{
    public static ButtonPreset Start(ButtonTexts? texts = null) =>
        PrimaryWithIcon(IconType.Play, texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Start });

    public static ButtonPreset SaveSession(ButtonTexts? texts = null) =>
        Primary(texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.SaveSession });

    public static ButtonPreset ContinueTraining(ButtonTexts? texts = null) =>
        Secondary(texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.ContinueTraining });

    public static ButtonPreset QuickAction() => QuickAction(null);

    public static ButtonPreset QuickAction(IconType? icon = null, ButtonTexts? texts = null)
    {
        var preset = Secondary(texts);
        return preset with
        {
            Icon = icon,
            Layout = ButtonLayout.QuickAction,
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius5, Height = BaseSize.Size20 },
            Colors = preset.Colors with { DetailColor = SemanticColor.ForegroundMuted },
            Typography = preset.Typography with { Size = TextSize.Small },
            DetailTypography = preset.DetailTypography with { Size = TextSize.XSmall, Weight = TextWeight.Regular }
        };
    }

    public static ButtonPreset QuickTraining(ButtonTexts? texts = null) =>
        QuickAction(IconType.LightningBolt, texts ?? new ButtonTexts
        {
            Text = UIDefaultTexts.Button.QuickTraining,
            Detail = UIDefaultTexts.Button.TemplatesAndFavourites
        });
}
