using System.Globalization;
using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Presets;

public sealed partial record ButtonPreset
{
    public static ButtonPreset TimerControl(ButtonTexts? texts = null) => TimerControl(null, texts);

    public static ButtonPreset TimerControl(IconType icon) => TimerControl(icon, null);

    public static ButtonPreset TimerControl(IconType? icon, ButtonTexts? texts)
    {
        var preset = IconOnly(icon, texts);
        return preset with
        {
            Dimensions = preset.Dimensions with { Height = BaseSize.Size14 }
        };
    }

    public static ButtonPreset Pause(ButtonTexts? texts = null) =>
        TimerControl(IconType.Pause, texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.PauseWorkout });

    public static ButtonPreset Play(ButtonTexts? texts = null) =>
        TimerControl(IconType.Play, texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.StartWorkout }) with
        {
            BackgroundColor = new ColorToken(PaletteColor.Primary500),
        };

    public static ButtonPreset Restart(ButtonTexts? texts = null) =>
        TimerControl(IconType.CircularArrowClockwise, texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.RestartWorkout }) with
        {
           BackgroundColor = new ColorToken(PaletteColor.Amber500),
        };
    
    public static ButtonPreset TimeAdjustment() => TimeAdjustment(null);

    public static ButtonPreset TimeAdjustment(ButtonTexts? texts) => Default with
    {
        Texts = texts ?? Default.Texts,
        FullWidth = true,
        Colors = Default.Colors with { TextColor = SemanticColor.ForegroundInverseSecondary, BackgroundColor = null },
        Typography = Default.Typography with { Size = TextSize.Large, Weight = TextWeight.Bold }
    };

    public static ButtonPreset TimeAdjustment(int seconds, ButtonTexts? texts = null) =>
        TimeAdjustment(texts ?? new ButtonTexts
        {
            Text = seconds.ToString("+0;−0;0", CultureInfo.InvariantCulture),
            Detail = UIDefaultTexts.Units.Seconds
        });

}
