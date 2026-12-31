using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class ButtonPage
{
    private string PreviewText { get; set; } = "Start";
    private string PreviewDetail { get; set; } = string.Empty;
    private ColorToken SelectedColor { get; set; } = SemanticColor.OnPrimary;
    private ColorToken? SelectedBackground { get; set; } = SemanticColor.Primary;
    private ColorToken? SelectedHoverTextColor { get; set; }
    private ColorToken? SelectedHoverIconColor { get; set; }
    private ColorToken? SelectedHoverBackgroundColor { get; set; }
    private ColorToken? SelectedClickTextColor { get; set; }
    private ColorToken? SelectedClickIconColor { get; set; }
    private ColorToken? SelectedClickBackgroundColor { get; set; }
    private ColorToken? SelectedBorder { get; set; }
    private BaseRadius SelectedRadius { get; set; } = BaseRadius.Radius26;
    private BaseHeight SelectedHeight { get; set; } = BaseHeight.Height52;
    private BaseWidth? SelectedWidth { get; set; }
    private Icon? SelectedIcon { get; set; } = Icon.Play;
    private ColorToken? SelectedIconColor { get; set; }
    private ButtonIconPosition SelectedIconPosition { get; set; } = ButtonIconPosition.Leading;
    private TextSize SelectedTextSize { get; set; } = TextSize.Size24;
    private TextWeight SelectedTextWeight { get; set; } = TextWeight.SemiBold;
    private TextSize SelectedDetailSize { get; set; } = TextSize.Size10;
    private TextWeight SelectedDetailWeight { get; set; } = TextWeight.Medium;
    private TextFont SelectedDetailFont { get; set; } = TextFont.InterTight;
    private TextFont SelectedFont { get; set; } = TextFont.InterTight;
    private ButtonLayout SelectedLayout { get; set; } = ButtonLayout.Standard;
    private bool PreviewDisabled { get; set; }
    private bool PreviewFullWidth { get; set; }
    private bool PreviewNullValue { get; set; }
    private int ClickCount { get; set; }
    private string LastValue { get; set; } = "None";

    private ComponentTypography PreviewTypography => new()
    {
        Size = SelectedTextSize,
        Weight = SelectedTextWeight,
        Font = SelectedFont
    };

    private ComponentTypography PreviewDetailTypography => new()
    {
        Size = SelectedDetailSize,
        Weight = SelectedDetailWeight,
        Font = SelectedDetailFont
    };

    private ComponentColors PreviewColors => new()
    {
        TextColor = SelectedColor,
        BackgroundColor = SelectedBackground,
        BorderColor = SelectedBorder,
        IconColor = SelectedIconColor
    };

    private InteractionColors PreviewInteractionColors => new()
    {
        HoverTextColor = SelectedHoverTextColor,
        HoverIconColor = SelectedHoverIconColor,
        HoverBackgroundColor = SelectedHoverBackgroundColor,
        ClickTextColor = SelectedClickTextColor,
        ClickIconColor = SelectedClickIconColor,
        ClickBackgroundColor = SelectedClickBackgroundColor
    };

    private ComponentDimensions PreviewDimensions => new()
    {
        Radius = SelectedRadius,
        Height = SelectedHeight,
        Width = SelectedWidth
    };

    private void RecordTimeAdjustment(int? value) => RecordClick(value?.ToString());

    private void RecordClick(string? value)
    {
        ClickCount++;
        LastValue = value ?? "null";
    }
}
