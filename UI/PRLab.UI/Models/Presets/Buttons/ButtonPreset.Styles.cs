using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Presets;

public sealed partial record ButtonPreset
{
    public static ButtonPreset Primary() => Primary(null);

    public static ButtonPreset Primary(ButtonTexts? texts) => Default with
    {
        Texts = texts ?? Default.Texts,
        FullWidth = true
    };

    public static ButtonPreset PrimaryWithIcon() => PrimaryWithIcon(null);

    public static ButtonPreset PrimaryWithIcon(IconType? icon = null, ButtonTexts? texts = null)
    {
        var preset = Primary(texts);
        return preset with
        {
            Icon = icon,
            Colors = preset.Colors with { IconColor = SemanticColor.Foreground },
            Dimensions = preset.Dimensions with { Height = BaseSize.Size13 },
            Typography = preset.Typography with { Size = TextSize.XXLarge }
        };
    }

    public static ButtonPreset Secondary() => Secondary(null);

    public static ButtonPreset Secondary(ButtonTexts? texts) => Default with
    {
        Texts = texts ?? Default.Texts,
        FullWidth = true,
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = Default.Dimensions with { Height = BaseSize.Size11 }
    };

    public static ButtonPreset SecondaryCompact() => SecondaryCompact(null);

    public static ButtonPreset SecondaryCompact(ButtonTexts? texts)
    {
        var preset = Secondary(texts);
        return preset with
        {
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius2 }
        };
    }

    public static ButtonPreset DestructiveOutline() => DestructiveOutline(null);

    public static ButtonPreset DestructiveOutline(ButtonTexts? texts)
    {
        var preset = SecondaryCompact(texts);
        return preset with
        {
            Colors = preset.Colors with { TextColor = SemanticColor.ForegroundError, BackgroundColor = SemanticColor.Surface, BorderColor = SemanticColor.Error }
        };
    }

    public static ButtonPreset Outline() => Outline(null);

    public static ButtonPreset Outline(ButtonTexts? texts)
    {
        var preset = Secondary(texts);
        return preset with
        {
            FullWidth = false,
            Colors = preset.Colors with { BackgroundColor = null, BorderColor = SemanticColor.Border }
        };
    }

    public static ButtonPreset Transparent() => Transparent(null);

    public static ButtonPreset Transparent(IconType? icon = null, ButtonTexts? texts = null) => Default with
    {
        Icon = icon,
        Texts = texts ?? Default.Texts,
        IconPosition = ButtonIconPosition.Trailing,
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = null },
        Dimensions = Default.Dimensions with { Height = BaseSize.Size8 },
        Typography = Default.Typography with { Size = TextSize.Small, Weight = TextWeight.Medium }
    };

    public static ButtonPreset IconOnly() => IconOnly(null);

    public static ButtonPreset IconOnly(IconType? icon = null, ButtonTexts? texts = null) => Default with
    {
        Icon = icon,
        Texts = texts ?? Default.Texts,
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = Default.Dimensions with { Height = BaseSize.Size13 }
    };
}
