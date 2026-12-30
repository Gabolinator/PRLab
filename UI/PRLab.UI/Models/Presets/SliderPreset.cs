using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.Presets;

public sealed record SliderPreset
{
    public string? Label { get; init; } = "Slide to confirm";
    public BaseColor? BackgroundColor { get; init; } = BaseColor.Accent;
    public BaseColor? EndBackgroundColor { get; init; }
    public BaseColor? BorderColor { get; init; }
    public BaseColor LabelColor { get; init; } = BaseColor.OnAccent;
    public BaseColor? HandleBackgroundColor { get; init; } = BaseColor.OnAccent;
    public BaseColor HandleIconColor { get; init; } = BaseColor.ActionNeutral;
    public BaseColor? HandleHoverTextColor { get; init; }
    public BaseColor? HandleHoverIconColor { get; init; }
    public BaseColor? HandleHoverBackgroundColor { get; init; } = BaseColor.SliderProgressionHandleHover;
    public BaseColor? HandleClickTextColor { get; init; }
    public BaseColor? HandleClickIconColor { get; init; }
    public BaseColor? HandleClickBackgroundColor { get; init; } = BaseColor.SliderProgressionHandleClick;
    public Icon? HandleIcon { get; init; } = Icon.DoubleChevronRight;
    public Icon? TrailingIcon { get; init; }
    public BaseColor? TrailingIconColor { get; init; }
    public BaseHeight Height { get; init; } = BaseHeight.Height56;
    public BaseHeight HandleHeight { get; init; } = BaseHeight.Height46;
    public BaseRadius Radius { get; init; } = BaseRadius.Radius28;
    public BaseRadius HandleRadius { get; init; } = BaseRadius.Radius23;
    public TextSize TextSize { get; init; } = TextSize.Size15;
    public TextWeight TextWeight { get; init; } = TextWeight.SemiBold;
    public TextFont Font { get; init; } = TextFont.InterTight;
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
        BackgroundColor = BaseColor.ActionNeutral,
        HandleBackgroundColor = BaseColor.SliderResumeHandle,
        HandleHoverBackgroundColor = BaseColor.SliderResumeHandleHover,
        HandleClickBackgroundColor = BaseColor.SliderResumeHandleClick,
        HandleIconColor = BaseColor.Accent,
        LabelColor = BaseColor.Text
    };

    public static SliderPreset Caution() => Default with
    {
        Label = "Slide to finish early",
        BackgroundColor = BaseColor.ActionCaution,
        HandleBackgroundColor = BaseColor.SliderCautionHandle,
        HandleHoverBackgroundColor = BaseColor.SliderCautionHandleHover,
        HandleClickBackgroundColor = BaseColor.SliderCautionHandleClick,
        LabelColor = BaseColor.SliderCautionText
    };

    public static SliderPreset Destructive() => Default with
    {
        Label = "Slide to discard workout",
        BackgroundColor = BaseColor.ActionDestructive,
        HandleBackgroundColor = BaseColor.OnActionDestructive,
        HandleHoverBackgroundColor = BaseColor.SliderDestructiveHandleHover,
        HandleClickBackgroundColor = BaseColor.SliderDestructiveHandleClick,
        LabelColor = BaseColor.OnActionDestructive
    };

    public static SliderPreset DisabledSlider() => Default with
    {
        Label = "Slide to save",
        BackgroundColor = BaseColor.SliderDisabledTrack,
        HandleBackgroundColor = BaseColor.SliderDisabledHandle,
        HandleHoverBackgroundColor = null,
        HandleClickBackgroundColor = null,
        HandleIconColor = BaseColor.SliderDisabledIcon,
        LabelColor = BaseColor.SliderDisabledText,
        Disabled = true
    };

    public static SliderPreset GoTo() => Resume() with
    {
        Label = "Go To",
        BorderColor = BaseColor.Accent,
        Height = BaseHeight.Height46,
        HandleHeight = BaseHeight.Height36,
        Radius = BaseRadius.Radius23,
        HandleRadius = BaseRadius.Radius18,
        TextSize = TextSize.Size14
    };
}
