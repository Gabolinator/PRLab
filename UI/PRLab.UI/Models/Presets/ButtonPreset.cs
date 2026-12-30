using System.Globalization;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using IconType = PRLab.UI.Models.Enums.Icon;

namespace PRLab.UI.Models.Presets;

public sealed record ButtonPreset
{
    public string? Text { get; init; } = string.Empty;
    public string? Detail { get; init; }
    public BaseColor? DetailColor { get; init; }
    public IconType? Icon { get; init; }
    public ButtonIconPosition IconPosition { get; init; } = ButtonIconPosition.Leading;
    public BaseColor Color { get; init; } = BaseColor.OnAccent;
    public BaseColor? IconColor { get; init; }
    public BaseColor? BackgroundColor { get; init; } = BaseColor.Accent;
    public BaseColor? HoverTextColor { get; init; }
    public BaseColor? HoverIconColor { get; init; }
    public BaseColor? HoverBackgroundColor { get; init; }
    public BaseColor? ClickTextColor { get; init; }
    public BaseColor? ClickIconColor { get; init; }
    public BaseColor? ClickBackgroundColor { get; init; }
    public BaseColor? BorderColor { get; init; }
    public BaseRadius Radius { get; init; } = BaseRadius.Radius28;
    public BaseHeight Height { get; init; } = BaseHeight.Height56;
    public BaseWidth? Width { get; init; }
    public TextSize TextSize { get; init; } = TextSize.Size16;
    public TextWeight TextWeight { get; init; } = TextWeight.SemiBold;
    public TextSize DetailSize { get; init; } = TextSize.Size10;
    public TextWeight DetailWeight { get; init; } = TextWeight.Medium;
    public TextFont Font { get; init; } = TextFont.InterTight;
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

    public static ButtonPreset PrimaryWithIcon() => Primary() with
    {
        IconColor = BaseColor.Text,
        TextSize = TextSize.Size24,
        Radius = BaseRadius.Radius26,
        Height = BaseHeight.Height52
    };

    public static ButtonPreset Secondary() => Default with
    {
        Color = BaseColor.Text,
        BackgroundColor = BaseColor.Secondary,
        Radius = BaseRadius.Radius22,
        Height = BaseHeight.Height44,
        FullWidth = true
    };

    public static ButtonPreset SecondaryCompact() => Secondary() with
    {
        Radius = BaseRadius.Radius10,
        TextSize = TextSize.Size15
    };

    public static ButtonPreset DestructiveOutline() => SecondaryCompact() with
    {
        Color = BaseColor.OnActionDestructive,
        BackgroundColor = BaseColor.Surface,
        BorderColor = BaseColor.ActionDestructive
    };

    public static ButtonPreset Outline() => Secondary() with
    {
        BackgroundColor = null,
        BorderColor = BaseColor.Divider,
        FullWidth = false
    };

    public static ButtonPreset Transparent() => Default with
    {
        Color = BaseColor.Text,
        BackgroundColor = null,
        Radius = BaseRadius.Radius17,
        Height = BaseHeight.Height34,
        TextSize = TextSize.Size14,
        TextWeight = TextWeight.Medium,
        IconPosition = ButtonIconPosition.Trailing
    };

    public static ButtonPreset IconOnly() => Default with
    {
        Color = BaseColor.Text,
        BackgroundColor = BaseColor.Secondary,
        Radius = BaseRadius.Radius26,
        Height = BaseHeight.Height52
    };

    public static ButtonPreset TimeAdjustment() => Default with
    {
        Color = BaseColor.Secondary,
        BackgroundColor = null,
        TextSize = TextSize.Size18,
        TextWeight = TextWeight.Bold,
        FullWidth = true
    };

    public static ButtonPreset WorkoutAction() => SecondaryCompact() with
    {
        TextSize = TextSize.Size14
    };

    public static ButtonPreset QuickAction() => Secondary() with
    {
        Radius = BaseRadius.Radius20,
        Height = BaseHeight.Height83,
        TextSize = TextSize.Size13,
        DetailSize = TextSize.Size12,
        DetailWeight = TextWeight.Regular,
        DetailColor = BaseColor.Muted,
        Layout = ButtonLayout.QuickAction
    };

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
        BackgroundColor = BaseColor.Timer,
        Color = BaseColor.TimerText,
        TextSize = TextSize.Size14,
        Radius = BaseRadius.Radius23,
        Height = BaseHeight.Height46,
        Width = BaseWidth.Width230
    };

    public static ButtonPreset Calendar() => IconOnly() with
    {
        Icon = IconType.Grid,
        AriaLabel = "Calendar"
    };

    public static ButtonPreset Pause() => IconOnly() with
    {
        Icon = IconType.Pause,
        AriaLabel = "Pause workout",
        Radius = BaseRadius.Radius28,
        Height = BaseHeight.Height56
    };

    public static ButtonPreset Close() => IconOnly() with
    {
        Icon = IconType.Cross,
        AriaLabel = "Close",
        Radius = BaseRadius.Radius17,
        Height = BaseHeight.Height34
    };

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
