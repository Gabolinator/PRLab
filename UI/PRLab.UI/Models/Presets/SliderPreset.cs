using PRLab.UI.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Sliders;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record SliderPreset
{
    public ComponentTypography Typography { get; init; } = new() { Size = TextSize.Medium, Weight = TextWeight.SemiBold };
    public ComponentColors Colors { get; init; } = new() { TextColor = SemanticColor.OnPrimary, BackgroundColor = SemanticColor.Primary };
    public ComponentColors HandleColors { get; init; } = new() { TextColor = SemanticColor.SurfaceNeutral, BackgroundColor = SemanticColor.OnPrimary };
    private InteractionColors _handleInteractionColors = new();

    public bool UseDefaultHandleHoverBackground { get; init; } = true;
    public bool UseDefaultHandleClickBackground { get; init; } = true;

    public InteractionColors HandleInteractionColors
    {
        get => _handleInteractionColors;
        init
        {
            _handleInteractionColors = value;
            UseDefaultHandleHoverBackground = false;
            UseDefaultHandleClickBackground = false;
        }
    }
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Full, Height = BaseSize.Size14 };
    public ComponentDimensions HandleDimensions { get; init; } = new() { Radius = BaseRadius.Full, Height = BaseSize.Size12 };

    public string? Label { get; init; } = UIDefaultTexts.Slider.Confirm;
    public string? UnlockedLabel { get; init; }
    public ColorToken? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public ColorToken? EndBackgroundColor { get; init; }
    public ColorToken? UnlockedBackgroundColor { get; init; }
    public ColorToken? UnlockedLabelColor { get; init; }
    public ColorToken? UnlockedHandleBackgroundColor { get; init; }
    public ColorToken? UnlockedHandleIconColor { get; init; }
    public ColorToken? UnlockedHandleBorderColor { get; init; }
    public SliderDragOptions DragOptions { get; init; } = new();
    public bool EnableInertia { get; init; } = true;
    public ColorToken? BorderColor { get => Colors.BorderColor; init => Colors = Colors with { BorderColor = value }; }
    public ColorToken LabelColor { get => Colors.TextColor; init => Colors = Colors with { TextColor = value }; }
    public ColorToken? HandleBackgroundColor { get => HandleColors.BackgroundColor; init => HandleColors = HandleColors with { BackgroundColor = value }; }
    public ColorToken HandleIconColor { get => HandleColors.IconColor ?? HandleColors.TextColor; init => HandleColors = HandleColors with { IconColor = value }; }
    public ColorToken? HandleHoverTextColor { get => HandleInteractionColors.HoverTextColor; init => _handleInteractionColors = _handleInteractionColors with { HoverTextColor = value }; }
    public ColorToken? HandleHoverIconColor { get => HandleInteractionColors.HoverIconColor; init => _handleInteractionColors = _handleInteractionColors with { HoverIconColor = value }; }
    public ColorToken? HandleHoverBackgroundColor
    {
        get => HandleInteractionColors.HoverBackgroundColor;
        init
        {
            _handleInteractionColors = _handleInteractionColors with { HoverBackgroundColor = value };
            UseDefaultHandleHoverBackground = false;
        }
    }
    public ColorToken? HandleClickTextColor { get => HandleInteractionColors.ClickTextColor; init => _handleInteractionColors = _handleInteractionColors with { ClickTextColor = value }; }
    public ColorToken? HandleClickIconColor { get => HandleInteractionColors.ClickIconColor; init => _handleInteractionColors = _handleInteractionColors with { ClickIconColor = value }; }
    public ColorToken? HandleClickBackgroundColor
    {
        get => HandleInteractionColors.ClickBackgroundColor;
        init
        {
            _handleInteractionColors = _handleInteractionColors with { ClickBackgroundColor = value };
            UseDefaultHandleClickBackground = false;
        }
    }
    public IconType? HandleIcon { get; init; } = IconType.DoubleChevronRight;
    public IconType? UnlockedHandleIcon { get; init; }
    public IconType? TrailingIcon { get; init; }
    public ColorToken? TrailingIconColor { get => Colors.IconColor; init => Colors = Colors with { IconColor = value }; }
    public BaseSize Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseSize HandleHeight { get => HandleDimensions.Height; init => HandleDimensions = HandleDimensions with { Height = value }; }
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
        Label = UIDefaultTexts.Slider.CompleteSet
    };

    public static SliderPreset Resume() => Default with
    {
        Label = UIDefaultTexts.Slider.Resume,
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceNeutral, TextColor = SemanticColor.OnSurfaceNeutral },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Neutral800, IconColor = SemanticColor.Primary }
    };

    public static SliderPreset Caution() => Default with
    {
        Label = UIDefaultTexts.Slider.FinishEarly,
        Colors = Default.Colors with { BackgroundColor = SemanticColor.Warning, TextColor = SemanticColor.OnWarning },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Amber900 }
    };

    public static SliderPreset Destructive() => Default with
    {
        Label = UIDefaultTexts.Slider.DiscardWorkout,
        Colors = Default.Colors with { BackgroundColor = SemanticColor.Error, TextColor = SemanticColor.OnError },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Red950 }
    };

    public static SliderPreset DisabledSlider() => Default with
    {
        Label = UIDefaultTexts.Slider.Save,
        Disabled = true,
        Colors = Default.Colors with { BackgroundColor = PaletteColor.Neutral200, TextColor = PaletteColor.Neutral600 },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Neutral350, IconColor = PaletteColor.Neutral500 },
        HandleInteractionColors = Default.HandleInteractionColors with { HoverBackgroundColor = null, ClickBackgroundColor = null }
    };

    public static SliderPreset GoTo()
    {
        var preset = Resume();
        return preset with
        {
            Label = UIDefaultTexts.Slider.GoTo,
            Colors = preset.Colors with { BorderColor = SemanticColor.Primary },
            Dimensions = preset.Dimensions with { Height = BaseSize.Size12, Radius = BaseRadius.Full },
            HandleDimensions = preset.HandleDimensions with { Height = BaseSize.Size9, Radius = BaseRadius.Full },
            Typography = preset.Typography with { Size = TextSize.Small }
        };
    }
}
