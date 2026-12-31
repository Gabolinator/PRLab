using PRLab.UI.Models.Content;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed partial record ButtonPreset
{
    public ComponentTypography Typography { get; init; } = new() { Size = TextSize.Medium, Weight = TextWeight.SemiBold };
    public ComponentTypography DetailTypography { get; init; } = new() { Size = TextSize.XXSmall, Weight = TextWeight.Medium };
    public ComponentColors Colors { get; init; } = new() { TextColor = SemanticColor.OnPrimary, BackgroundColor = SemanticColor.Primary };
    public InteractionColors InteractionColors { get; init; } = new();
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Full, Height = BaseSize.Size14 };

    public ButtonTexts Texts { get; init; } = new();
    public IconType? Icon { get; init; }
    public ButtonIconPosition IconPosition { get; init; } = ButtonIconPosition.Leading;
    public bool FullWidth { get; init; }
    public ButtonContentAlignment ContentAlignment { get; init; } = ButtonContentAlignment.Center;
    public ButtonLayout Layout { get; init; } = ButtonLayout.Standard;
    public bool Disabled { get; init; }

     public ColorToken? DetailColor { get => Colors.DetailColor; init => Colors = Colors with { DetailColor = value }; }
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
    
    public static ButtonPreset Default { get; } = new();
}


