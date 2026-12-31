using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record SliderPreset
{
    public ComponentTypography Typography { get; init; } = new() { Size = TextSize.Size15, Weight = TextWeight.SemiBold };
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
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Radius28, Height = BaseHeight.Height56 };
    public ComponentDimensions HandleDimensions { get; init; } = new() { Radius = BaseRadius.Radius23, Height = BaseHeight.Height46 };

    public string? Label { get; init; } = "Slide to confirm";
    public ColorToken? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public ColorToken? EndBackgroundColor { get; init; }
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
    public Icon? HandleIcon { get; init; } = Icon.DoubleChevronRight;
    public Icon? TrailingIcon { get; init; }
    public ColorToken? TrailingIconColor { get => Colors.IconColor; init => Colors = Colors with { IconColor = value }; }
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
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceNeutral, TextColor = SemanticColor.OnSurfaceNeutral },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Neutral800, IconColor = SemanticColor.Primary }
    };

    public static SliderPreset Caution() => Default with
    {
        Label = "Slide to finish early",
        Colors = Default.Colors with { BackgroundColor = SemanticColor.Warning, TextColor = SemanticColor.OnWarning },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Amber900 }
    };

    public static SliderPreset Destructive() => Default with
    {
        Label = "Slide to discard workout",
        Colors = Default.Colors with { BackgroundColor = SemanticColor.Error, TextColor = SemanticColor.OnError },
        HandleColors = Default.HandleColors with { BackgroundColor = PaletteColor.Red950 }
    };

    public static SliderPreset DisabledSlider() => Default with
    {
        Label = "Slide to save",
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
            Label = "Go To",
            Colors = preset.Colors with { BorderColor = SemanticColor.Primary },
            Dimensions = preset.Dimensions with { Height = BaseHeight.Height46, Radius = BaseRadius.Radius23 },
            HandleDimensions = preset.HandleDimensions with { Height = BaseHeight.Height36, Radius = BaseRadius.Radius18 },
            Typography = preset.Typography with { Size = TextSize.Size14 }
        };
    }
}
