using System.Globalization;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using IconType = PRLab.UI.Models.Enums.Icon;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record ButtonPreset
{
    public ComponentTypography Typography { get; init; } = new() { Size = TextSize.Size16, Weight = TextWeight.SemiBold };
    public ComponentTypography DetailTypography { get; init; } = new() { Size = TextSize.Size10, Weight = TextWeight.Medium };
    public ComponentColors Colors { get; init; } = new() { TextColor = SemanticColor.OnPrimary, BackgroundColor = SemanticColor.Primary };
    public InteractionColors InteractionColors { get; init; } = new();
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Radius28, Height = BaseHeight.Height56 };

    public string? Text { get; init; } = string.Empty;
    public string? Detail { get; init; }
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
    public BaseHeight Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseWidth? Width { get => Dimensions.Width; init => Dimensions = Dimensions with { Width = value }; }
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
    public string? AriaLabel { get; init; }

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
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius26, Height = BaseHeight.Height52 },
            Typography = preset.Typography with { Size = TextSize.Size24 }
        };
    }

    public static ButtonPreset Secondary() => Default with
    {
        FullWidth = true,
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Radius22, Height = BaseHeight.Height44 }
    };

    public static ButtonPreset SecondaryCompact()
    {
        var preset = Secondary();
        return preset with
        {
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius10 },
            Typography = preset.Typography with { Size = TextSize.Size15 }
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
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Radius17, Height = BaseHeight.Height34 },
        Typography = Default.Typography with { Size = TextSize.Size14, Weight = TextWeight.Medium }
    };

    public static ButtonPreset IconOnly() => Default with
    {
        Colors = Default.Colors with { TextColor = SemanticColor.Foreground, BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Radius26, Height = BaseHeight.Height52 }
    };

    public static ButtonPreset TimeAdjustment() => Default with
    {
        FullWidth = true,
        Colors = Default.Colors with { TextColor = SemanticColor.ForegroundInverseSecondary, BackgroundColor = null },
        Typography = Default.Typography with { Size = TextSize.Size18, Weight = TextWeight.Bold }
    };

    public static ButtonPreset WorkoutAction()
    {
        var preset = SecondaryCompact();
        return preset with
        {
            Typography = preset.Typography with { Size = TextSize.Size14 }
        };
    }

    public static ButtonPreset QuickAction()
    {
        var preset = Secondary();
        return preset with
        {
            Layout = ButtonLayout.QuickAction,
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius20, Height = BaseHeight.Height83 },
            Colors = preset.Colors with { DetailColor = SemanticColor.ForegroundMuted },
            Typography = preset.Typography with { Size = TextSize.Size13 },
            DetailTypography = preset.DetailTypography with { Size = TextSize.Size12, Weight = TextWeight.Regular }
        };
    }

    public static ButtonPreset Start() => PrimaryWithIcon() with
    {
        Text = "Start",
        Icon = IconType.Play
    };

    public static ButtonPreset SaveSession() => Primary() with { Text = "Save session" };

    public static ButtonPreset ContinueTraining() => Secondary() with { Text = "Continue training" };

    public static ButtonPreset Cancel() => SecondaryCompact() with { Text = "Cancel" };

    public static ButtonPreset SkipSet() => DestructiveOutline() with { Text = "Skip set" };

    public static ButtonPreset OutlineOverview() => Outline() with { Text = "Overview" };

    public static ButtonPreset ViewWorkout() => Transparent() with
    {
        Text = "View workout",
        Icon = IconType.ArrowRight
    };

    public static ButtonPreset BackToCurrentStep() => Default with
    {
        Text = "Back to current step",
        Icon = IconType.ArrowUp,
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceInverse, TextColor = SemanticColor.ForegroundInverse },
        Dimensions = Default.Dimensions with { Radius = BaseRadius.Radius23, Height = BaseHeight.Height46, Width = BaseWidth.Width230 },
        Typography = Default.Typography with { Size = TextSize.Size14 }
    };

    public static ButtonPreset Calendar() => IconOnly() with
    {
        Icon = IconType.Grid,
        AriaLabel = "Calendar"
    };

    public static ButtonPreset Pause()
    {
        var preset = IconOnly();
        return preset with
        {
            Icon = IconType.Pause,
            AriaLabel = "Pause workout",
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius28, Height = BaseHeight.Height56 }
        };
    }

    public static ButtonPreset Close()
    {
        var preset = IconOnly();
        return preset with
        {
            Icon = IconType.Cross,
            AriaLabel = "Close",
            Dimensions = preset.Dimensions with { Radius = BaseRadius.Radius17, Height = BaseHeight.Height34 }
        };
    }

    public static ButtonPreset TimeAdjustment(int seconds) => TimeAdjustment() with
    {
        Text = seconds.ToString("+0;−0;0", CultureInfo.InvariantCulture),
        Detail = "sec"
    };

    public static ButtonPreset LogResults() => WorkoutAction() with
    {
        Text = "Log results",
        Icon = IconType.Clipboard
    };

    public static ButtonPreset AdjustLoad() => WorkoutAction() with
    {
        Text = "Adjust load",
        Icon = IconType.Dumbbell
    };

    public static ButtonPreset AdjustRest() => WorkoutAction() with
    {
        Text = "Adjust rest",
        Icon = IconType.Clock
    };

    public static ButtonPreset Overview() => WorkoutAction() with
    {
        Text = "Overview",
        Icon = IconType.Document
    };

    public static ButtonPreset QuickTraining() => QuickAction() with
    {
        Text = "Quick training",
        Detail = "Templates & favourites",
        Icon = IconType.LightningBolt
    };
}
