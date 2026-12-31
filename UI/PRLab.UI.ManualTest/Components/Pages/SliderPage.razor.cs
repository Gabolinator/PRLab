using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Sliders;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class SliderPage
{
    private string? PreviewLabel { get; set; } = SliderPreset.Default.Label;
    private string PreviewUnlockedLabel { get; set; } = "Unlocked";
    private bool UseUnlockedLabel { get; set; } = true;
    private IconType? SelectedUnlockedIcon { get; set; } = IconType.Checkmark;
    private ColorToken? SelectedBackground { get; set; } = SliderPreset.Default.BackgroundColor;
    private ColorToken? SelectedEndBackground { get; set; } = SemanticColor.PrimarySubtle;
    private ColorToken? SelectedUnlockedBackground { get; set; } = SemanticColor.Warning;
    private ColorToken? SelectedUnlockedLabel { get; set; } = SemanticColor.OnWarning;
    private ColorToken? SelectedUnlockedHandleBackground { get; set; } = SemanticColor.OnWarning;
    private ColorToken? SelectedUnlockedHandleIcon { get; set; } = SemanticColor.Warning;
    private ColorToken? SelectedUnlockedHandleBorder { get; set; }
    private bool EnableInertia { get; set; } = SliderPreset.Default.EnableInertia;
    private double InertiaDeceleration { get; set; } = SliderPreset.Default.DragOptions.InertiaDeceleration;
    private double MinimumInertiaVelocity { get; set; } = SliderPreset.Default.DragOptions.MinimumInertiaVelocity;
    private int VelocitySampleWindowMilliseconds { get; set; } = SliderPreset.Default.DragOptions.VelocitySampleWindowMilliseconds;
    private ColorToken? SelectedBorder { get; set; }
    private ColorToken SelectedLabelColor { get; set; } = SliderPreset.Default.LabelColor;
    private ColorToken? SelectedHandleBackground { get; set; } = SliderPreset.Default.HandleBackgroundColor;
    private ColorToken SelectedHandleIconColor { get; set; } = SliderPreset.Default.HandleIconColor;
    private ColorToken? SelectedHandleHoverTextColor { get; set; } = SliderPreset.Default.HandleHoverTextColor;
    private ColorToken? SelectedHandleHoverIconColor { get; set; } = SliderPreset.Default.HandleHoverIconColor;
    private ColorToken? SelectedHandleHoverBackgroundColor { get; set; } = SliderPreset.Default.HandleHoverBackgroundColor;
    private ColorToken? SelectedHandleClickTextColor { get; set; } = SliderPreset.Default.HandleClickTextColor;
    private ColorToken? SelectedHandleClickIconColor { get; set; } = SliderPreset.Default.HandleClickIconColor;
    private ColorToken? SelectedHandleClickBackgroundColor { get; set; } = SliderPreset.Default.HandleClickBackgroundColor;
    private IconType? SelectedHandleIcon { get; set; } = SliderPreset.Default.HandleIcon;
    private IconType? SelectedTrailingIcon { get; set; }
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

    private SliderDragOptions PreviewDragOptions => new()
    {
        InertiaDeceleration = Math.Max(1, InertiaDeceleration),
        MinimumInertiaVelocity = Math.Max(0, MinimumInertiaVelocity),
        VelocitySampleWindowMilliseconds = Math.Max(1, VelocitySampleWindowMilliseconds)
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

    private bool UseDefaultHandleFeedback { get; set; } = true;

    private InteractionColors? PreviewHandleInteractionColors => UseDefaultHandleFeedback ? null : new()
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
