using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using System.Globalization;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using IconType = PRLab.UI.Models.Enums.Icon;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record ButtonPreset
{
    public ComponentTypography Typography { get; init; } = new() { Size = TextSize.Medium, Weight = TextWeight.SemiBold };
    public ComponentTypography DetailTypography { get; init; } = new() { Size = TextSize.XXSmall, Weight = TextWeight.Medium };
    public ComponentColors Colors { get; init; } = new() { TextColor = SemanticColor.OnPrimary, BackgroundColor = SemanticColor.Primary };
    public InteractionColors InteractionColors { get; init; } = new();
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Full, Height = BaseSize.Size14 };

    public ButtonTexts Texts { get; init; } = new();
    public ColorToken? DetailColor { get => Colors.DetailColor; init => Colors = Colors with { DetailColor = value }; }
    public IconType? Icon { get; init; }
    public ButtonIconPosition IconPosition { get; init; } = ButtonIconPosition.Leading;
    public ColorToken Color { get => Colors.TextColor; init => Colors = Colors with { TextColor = value }; }
    public ColorToken? IconColor { get => Colors.IconColor; init => Colors = Colors with { IconColor = value }; }
    public ColorToken? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public ColorToken? HoverTextColor { get => InteractionColors.HoverTextColor; init => InteractionColors = InteractionColors with { HoverTextColor = value }; }
    public ColorToken? HoverIconColor { get => InteractionColors.HoverIconColor; init => InteractionColors = InteractionColors with { HoverIconColor = value }; }
    public ColorToken? HoverBackgroundColor { get => InteractionColors.HoverBackgroundColor; init => InteractionColors = InteractionColors with { HoverBackgroundColor = value }; }
    public ColorToken? ClickTextColor { get => InteractionColors.ClickTextColor; init => InteractionColors = InteractionColors with { ClickTextColor = value }; }
    public ColorToken? ClickIconColor { get => InteractionColors.ClickIconColor; init => InteractionColors = InteractionColors with { ClickIconColor = value }; }
    public ColorToken? ClickBackgroundColor { get => InteractionColors.ClickBackgroundColor; init => InteractionColors = InteractionColors with { ClickBackgroundColor = value }; }
    public ColorToken? BorderColor { get => Colors.BorderColor; init => Colors = Colors with { BorderColor = value }; }
    public BaseRadius Radius { get => Dimensions.Radius; init => Dimensions = Dimensions with { Radius = value }; }
    public BaseSize Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseSize? Width { get => Dimensions.Width; init => Dimensions = Dimensions with { Width = value }; }
    public TextSize TextSize { get => Typography.Size; init => Typography = Typography with { Size = value }; }
    public TextWeight TextWeight { get => Typography.Weight; init => Typography = Typography with { Weight = value }; }
    public TextSize DetailSize { get => DetailTypography.Size; init => DetailTypography = DetailTypography with { Size = value }; }
    public TextWeight DetailWeight { get => DetailTypography.Weight; init => DetailTypography = DetailTypography with { Weight = value }; }
    public TextFont Font
    {
        get => Typography.Font;
        init
        {
            Typography = Typography with { Font = value };
            DetailTypography = DetailTypography with { Font = value };
        }
    }
    public bool FullWidth { get; init; }
    public ButtonContentAlignment ContentAlignment { get; init; } = ButtonContentAlignment.Center;
    public ButtonLayout Layout { get; init; } = ButtonLayout.Standard;
    public bool Disabled { get; init; }

    public static ButtonPreset Default { get; } = new();
    
    public static ButtonPreset Primary() => Default with
    {
        FullWidth = true
    };

    public static ButtonPreset PrimaryWithIcon()
    {
        var preset = Primary();
        return preset with
        {
            Colors = preset.Colors with { IconColor = SemanticColor.Foreground },
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size13 },
            Typography = preset.Typography with { Size = TextSize.XXLarge }
        };
    }

    public static ButtonPreset Secondary() => Default with
    {
        FullWidth = true,
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size11 }
    };

    public static ButtonPreset SecondaryCompact()
    {
        var preset = Secondary();
        return preset with
        {
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius2 },
            Typography = preset.Typography with { Size = TextSize.Medium }
        };
    }

    public static ButtonPreset DestructiveOutline()
    {
        var preset = SecondaryCompact();
        return preset with
        {
            Colors = preset.Colors with { TextColor = SemanticColor.ForegroundError, BackgroundColor = SemanticColor.Surface, BorderColor = SemanticColor.Error }
        };
    }

    public static ButtonPreset Outline()
    {
        var preset = Secondary();
        return preset with
        {
            FullWidth = false,
            Colors = preset.Colors with { BackgroundColor = null, BorderColor = SemanticColor.Border }
        };
    }

    public static ButtonPreset Transparent() => Default with
    {
        IconPosition = ButtonIconPosition.Trailing,
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = null },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size8 },
        Typography = Default.Typography with { Size = TextSize.Small, Weight = TextWeight.Medium }
    };

    public static ButtonPreset IconOnly() => Default with
    {
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size13 }
    };

    public static ButtonPreset TimeAdjustment() => Default with
    {
        FullWidth = true,
        Colors = Default.Colors with { TextColor = SemanticColor.ForegroundInverseSecondary, BackgroundColor = null },
        Typography = Default.Typography with { Size = TextSize.Large, Weight = TextWeight.Bold }
    };

    public static ButtonPreset WorkoutAction()
    {
        var preset = SecondaryCompact();
        return preset with
        {
            Typography = preset.Typography with { Size = TextSize.Small }
        };
    }

    public static ButtonPreset QuickAction()
    {
        var preset = Secondary();
        return preset with
        {
            Layout = ButtonLayout.QuickAction,
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius5, Height = BaseSize.Size20 },
            Colors = preset.Colors with { DetailColor = SemanticColor.ForegroundMuted },
            Typography = preset.Typography with { Size = TextSize.Small },
            DetailTypography = preset.DetailTypography with { Size = TextSize.XSmall, Weight = TextWeight.Regular }
        };
    }

    public static ButtonPreset Start(ButtonTexts? texts = null) => PrimaryWithIcon() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Start },
        Icon = IconType.Play
    };

    public static ButtonPreset SaveSession(ButtonTexts? texts = null) => Primary() with { Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.SaveSession } };

    public static ButtonPreset ContinueTraining(ButtonTexts? texts = null) => Secondary() with { Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.ContinueTraining } };

    public static ButtonPreset Cancel(ButtonTexts? texts = null) => SecondaryCompact() with { Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Cancel } };

    public static ButtonPreset SkipSet(ButtonTexts? texts = null) => DestructiveOutline() with { Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.SkipSet } };

    public static ButtonPreset OutlineOverview(ButtonTexts? texts = null) => Outline() with { Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Overview } };

    public static ButtonPreset ViewWorkout(ButtonTexts? texts = null) => Transparent() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.ViewWorkout },
        Icon = IconType.ArrowRight
    };

    public static ButtonPreset BackToCurrentStep(ButtonTexts? texts = null) => Default with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.BackToCurrentStep },
        Icon = IconType.ArrowUp,
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceInverse, TextColor = SemanticColor.ForegroundInverse },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size12, Width = BaseSize.Size56 },
        Typography = Default.Typography with { Size = TextSize.Small }
    };

    public static ButtonPreset Calendar(ButtonTexts? texts = null) => IconOnly() with
    {
        Icon = IconType.Grid,
        Texts = texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.Calendar }
    };

    public static ButtonPreset TimerControl(ButtonTexts? texts = null)
    {
        var preset = IconOnly();
        return preset with
        {
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size14 }
        };
    }
    
    public static ButtonPreset Pause(ButtonTexts? texts = null)
    {
        var preset = TimerControl();
        return preset with
        {
            Icon = IconType.Pause,
            Texts = texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.PauseWorkout },
        };
    }
    
    public static ButtonPreset Play(ButtonTexts? texts = null)
    {
        var preset = TimerControl();
        return preset with
        {
            Icon = IconType.Play,
            Texts = texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.StartWorkout },
        };
    }

    public static ButtonPreset Close(ButtonTexts? texts = null)
    {
        var preset = IconOnly();
        return preset with
        {
            Icon = IconType.Cross,
            Texts = texts ?? new ButtonTexts { AriaLabel = UIDefaultTexts.Button.Close },
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Full, Height = BaseSize.Size8 }
        };
    }

    public static ButtonPreset TimeAdjustment(int seconds, ButtonTexts? texts = null) => TimeAdjustment() with
    {
        Texts = texts ?? new ButtonTexts
        {
            Text = seconds.ToString("+0;−0;0", CultureInfo.InvariantCulture),
            Detail = UIDefaultTexts.Units.Seconds
        }
    };

    public static ButtonPreset LogResults(ButtonTexts? texts = null) => WorkoutAction() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.LogResults },
        Icon = IconType.Clipboard
    };

    public static ButtonPreset AdjustLoad(ButtonTexts? texts = null) => WorkoutAction() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.AdjustLoad },
        Icon = IconType.Dumbbell
    };

    public static ButtonPreset AdjustRest(ButtonTexts? texts = null) => WorkoutAction() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.AdjustRest },
        Icon = IconType.Clock
    };

    public static ButtonPreset Overview(ButtonTexts? texts = null) => WorkoutAction() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.Overview },
        Icon = IconType.Document
    };

    public static ButtonPreset QuickTraining(ButtonTexts? texts = null) => QuickAction() with
    {
        Texts = texts ?? new ButtonTexts { Text = UIDefaultTexts.Button.QuickTraining, Detail = UIDefaultTexts.Button.TemplatesAndFavourites },
        Icon = IconType.LightningBolt
    };
}
