using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class SliderPage
{
    private string? PreviewLabel { get; set; } = SliderPreset.Default.Label;
    private BaseColor? SelectedBackground { get; set; } = SliderPreset.Default.BackgroundColor;
    private BaseColor? SelectedEndBackground { get; set; } = BaseColor.AccentTint50;
    private BaseColor? SelectedBorder { get; set; }
    private BaseColor SelectedLabelColor { get; set; } = SliderPreset.Default.LabelColor;
    private BaseColor? SelectedHandleBackground { get; set; } = SliderPreset.Default.HandleBackgroundColor;
    private BaseColor SelectedHandleIconColor { get; set; } = SliderPreset.Default.HandleIconColor;
    private BaseColor? SelectedHandleHoverTextColor { get; set; } = SliderPreset.Default.HandleHoverTextColor;
    private BaseColor? SelectedHandleHoverIconColor { get; set; } = SliderPreset.Default.HandleHoverIconColor;
    private BaseColor? SelectedHandleHoverBackgroundColor { get; set; } = SliderPreset.Default.HandleHoverBackgroundColor;
    private BaseColor? SelectedHandleClickTextColor { get; set; } = SliderPreset.Default.HandleClickTextColor;
    private BaseColor? SelectedHandleClickIconColor { get; set; } = SliderPreset.Default.HandleClickIconColor;
    private BaseColor? SelectedHandleClickBackgroundColor { get; set; } = SliderPreset.Default.HandleClickBackgroundColor;
    private Icon? SelectedHandleIcon { get; set; } = SliderPreset.Default.HandleIcon;
    private Icon? SelectedTrailingIcon { get; set; }
    private TextSize SelectedTextSize { get; set; } = SliderPreset.Default.Typography.Size;
    private TextWeight SelectedTextWeight { get; set; } = SliderPreset.Default.Typography.Weight;
    private TextFont SelectedFont { get; set; } = SliderPreset.Default.Typography.Font;
    private bool PreviewDisabled { get; set; }
    private int CompletionCount { get; set; }
    private string LastCompleted { get; set; } = "None";

    private ComponentTypography PreviewTypography => new()
    {
        Size = SelectedTextSize,
        Weight = SelectedTextWeight,
        Font = SelectedFont
    };

    private ComponentColors PreviewColors => SliderPreset.Default.Colors with
    {
        BackgroundColor = SelectedBackground,
        BorderColor = SelectedBorder,
        TextColor = SelectedLabelColor
    };

    private ComponentColors PreviewHandleColors => SliderPreset.Default.HandleColors with
    {
        BackgroundColor = SelectedHandleBackground,
        IconColor = SelectedHandleIconColor
    };

    private InteractionColors PreviewHandleInteractionColors => new()
    {
        HoverTextColor = SelectedHandleHoverTextColor,
        HoverIconColor = SelectedHandleHoverIconColor,
        HoverBackgroundColor = SelectedHandleHoverBackgroundColor,
        ClickTextColor = SelectedHandleClickTextColor,
        ClickIconColor = SelectedHandleClickIconColor,
        ClickBackgroundColor = SelectedHandleClickBackgroundColor
    };

    private void RecordCompletion(string name)
    {
        CompletionCount++;
        LastCompleted = name;
    }
}
