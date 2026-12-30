using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record SliderPreset
{
    public ComponentTypography Typography { get; init; } = new() { Size = TextSize.Size15, Weight = TextWeight.SemiBold };
    public ComponentColors Colors { get; init; } = new() { TextColor = BaseColor.OnAccent, BackgroundColor = BaseColor.Accent };
    public ComponentColors HandleColors { get; init; } = new() { TextColor = BaseColor.ActionNeutral, BackgroundColor = BaseColor.OnAccent };
    public InteractionColors HandleInteractionColors { get; init; } = new() { HoverBackgroundColor = BaseColor.SliderProgressionHandleHover, ClickBackgroundColor = BaseColor.SliderProgressionHandleClick };
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Radius28, Height = BaseHeight.Height56 };
    public ComponentDimensions HandleDimensions { get; init; } = new() { Radius = BaseRadius.Radius23, Height = BaseHeight.Height46 };

    public string? Label { get; init; } = "Slide to confirm";
    public BaseColor? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public BaseColor? EndBackgroundColor { get; init; }
    public BaseColor? BorderColor { get => Colors.BorderColor; init => Colors = Colors with { BorderColor = value }; }
    public BaseColor LabelColor { get => Colors.TextColor; init => Colors = Colors with { TextColor = value }; }
    public BaseColor? HandleBackgroundColor { get => HandleColors.BackgroundColor; init => HandleColors = HandleColors with { BackgroundColor = value }; }
    public BaseColor HandleIconColor { get => HandleColors.IconColor ?? HandleColors.TextColor; init => HandleColors = HandleColors with { IconColor = value }; }
    public BaseColor? HandleHoverTextColor { get => HandleInteractionColors.HoverTextColor; init => HandleInteractionColors = HandleInteractionColors with { HoverTextColor = value }; }
    public BaseColor? HandleHoverIconColor { get => HandleInteractionColors.HoverIconColor; init => HandleInteractionColors = HandleInteractionColors with { HoverIconColor = value }; }
    public BaseColor? HandleHoverBackgroundColor { get => HandleInteractionColors.HoverBackgroundColor; init => HandleInteractionColors = HandleInteractionColors with { HoverBackgroundColor = value }; }
    public BaseColor? HandleClickTextColor { get => HandleInteractionColors.ClickTextColor; init => HandleInteractionColors = HandleInteractionColors with { ClickTextColor = value }; }
    public BaseColor? HandleClickIconColor { get => HandleInteractionColors.ClickIconColor; init => HandleInteractionColors = HandleInteractionColors with { ClickIconColor = value }; }
    public BaseColor? HandleClickBackgroundColor { get => HandleInteractionColors.ClickBackgroundColor; init => HandleInteractionColors = HandleInteractionColors with { ClickBackgroundColor = value }; }
    public Icon? HandleIcon { get; init; } = Icon.DoubleChevronRight;
    public Icon? TrailingIcon { get; init; }
    public BaseColor? TrailingIconColor { get => Colors.IconColor; init => Colors = Colors with { IconColor = value }; }
    public BaseHeight Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseHeight HandleHeight { get => HandleDimensions.Height; init => HandleDimensions = HandleDimensions with { Height = value }; }
    public BaseRadius Radius { get => Dimensions.Radius; init => Dimensions = Dimensions with { Radius = value }; }
    public BaseRadius HandleRadius { get => HandleDimensions.Radius; init => HandleDimensions = HandleDimensions with { Radius = value }; }
    public TextSize TextSize { get => Typography.Size; init => Typography = Typography with { Size = value }; }
    public TextWeight TextWeight { get => Typography.Weight; init => Typography = Typography with { Weight = value }; }
    public TextFont Font { get => Typography.Font; init => Typography = Typography with { Font = value }; }
    public bool Disabled { get; init; }
    public string? AriaLabel { get; init; }

    public static SliderPreset Default { get; } = new();

    public static SliderPreset Progression() => Default with
    {
        Label = "Slide to complete set"
    };

    public static SliderPreset Resume() => Default with
    {
        Label = "Slide to resume",
        Colors = Default.Colors with { BackgroundColor = BaseColor.ActionNeutral, TextColor = BaseColor.Text },
        HandleColors = Default.HandleColors with { BackgroundColor = BaseColor.SliderResumeHandle, IconColor = BaseColor.Accent },
        HandleInteractionColors = Default.HandleInteractionColors with { HoverBackgroundColor = BaseColor.SliderResumeHandleHover, ClickBackgroundColor = BaseColor.SliderResumeHandleClick }
    };

    public static SliderPreset Caution() => Default with
    {
        Label = "Slide to finish early",
        Colors = Default.Colors with { BackgroundColor = BaseColor.ActionCaution, TextColor = BaseColor.SliderCautionText },
        HandleColors = Default.HandleColors with { BackgroundColor = BaseColor.SliderCautionHandle },
        HandleInteractionColors = Default.HandleInteractionColors with { HoverBackgroundColor = BaseColor.SliderCautionHandleHover, ClickBackgroundColor = BaseColor.SliderCautionHandleClick }
    };

    public static SliderPreset Destructive() => Default with
    {
        Label = "Slide to discard workout",
        Colors = Default.Colors with { BackgroundColor = BaseColor.ActionDestructive, TextColor = BaseColor.OnActionDestructive },
        HandleColors = Default.HandleColors with { BackgroundColor = BaseColor.OnActionDestructive },
        HandleInteractionColors = Default.HandleInteractionColors with { HoverBackgroundColor = BaseColor.SliderDestructiveHandleHover, ClickBackgroundColor = BaseColor.SliderDestructiveHandleClick }
    };

    public static SliderPreset DisabledSlider() => Default with
    {
        Label = "Slide to save",
        Disabled = true,
        Colors = Default.Colors with { BackgroundColor = BaseColor.SliderDisabledTrack, TextColor = BaseColor.SliderDisabledText },
        HandleColors = Default.HandleColors with { BackgroundColor = BaseColor.SliderDisabledHandle, IconColor = BaseColor.SliderDisabledIcon },
        HandleInteractionColors = Default.HandleInteractionColors with { HoverBackgroundColor = null, ClickBackgroundColor = null }
    };

    public static SliderPreset GoTo()
    {
        var preset = Resume();
        return preset with
        {
            Label = "Go To",
            Colors = preset.Colors with { BorderColor = BaseColor.Accent },
            Dimensions = preset.Dimensions with { Height = BaseHeight.Height46, Radius = BaseRadius.Radius23 },
            HandleDimensions = preset.HandleDimensions with { Height = BaseHeight.Height36, Radius = BaseRadius.Radius18 },
            Typography = preset.Typography with { Size = TextSize.Size14 }
        };
    }
}
