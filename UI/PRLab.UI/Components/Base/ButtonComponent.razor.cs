using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class ButtonComponent<TParam>
{
    [Parameter]
    public ButtonPreset? Preset { get; set; }

    [Parameter]
    public ComponentColors? Colors { get; set; }

    [Parameter]
    public InteractionColors? InteractionColors { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public ComponentTypography? Typography { get; set; }

    [Parameter]
    public ComponentTypography? DetailTypography { get; set; }

    [Parameter]
    public ButtonTexts? Texts { get; set; }

    [Parameter]
    public string? Text { get; set; } = ButtonPreset.Default.Texts.Text;

    [Parameter]
    public string? Detail { get; set; } = ButtonPreset.Default.Texts.Detail;

    [Parameter]
    public ColorToken? DetailColor { get; set; }

    [Parameter]
    public IconType? Icon { get; set; }

    [Parameter]
    public ButtonIconPosition IconPosition { get; set; } = ButtonPreset.Default.IconPosition;

    [Parameter]
    public ColorToken Color { get; set; } = ButtonPreset.Default.Color;

    [Parameter]
    public ColorToken? IconColor { get; set; }

    [Parameter]
    public ColorToken? BackgroundColor { get; set; } = ButtonPreset.Default.BackgroundColor;

    [Parameter]
    public ColorToken? HoverTextColor { get; set; }

    [Parameter]
    public ColorToken? HoverIconColor { get; set; }

    [Parameter]
    public ColorToken? HoverBackgroundColor { get; set; }

    [Parameter]
    public ColorToken? ClickTextColor { get; set; }

    [Parameter]
    public ColorToken? ClickIconColor { get; set; }

    [Parameter]
    public ColorToken? ClickBackgroundColor { get; set; }

    [Parameter]
    public ColorToken? BorderColor { get; set; }

    [Parameter]
    public BaseRadius Radius { get; set; } = ButtonPreset.Default.Radius;

    [Parameter]
    public BaseSize Height { get; set; } = ButtonPreset.Default.Height;

    [Parameter]
    public BaseSize? Width { get; set; }

    [Parameter]
    public TextSize TextSize { get; set; } = ButtonPreset.Default.TextSize;

    [Parameter]
    public TextWeight TextWeight { get; set; } = ButtonPreset.Default.TextWeight;

    [Parameter]
    public TextSize DetailSize { get; set; } = ButtonPreset.Default.DetailSize;

    [Parameter]
    public TextWeight DetailWeight { get; set; } = ButtonPreset.Default.DetailWeight;

    [Parameter]
    public TextFont Font { get; set; } = ButtonPreset.Default.Font;

    [Parameter]
    public TextFont? DetailFont { get; set; }

    [Parameter]
    public bool FullWidth { get; set; }

    [Parameter]
    public ButtonContentAlignment ContentAlignment { get; set; } = ButtonPreset.Default.ContentAlignment;

    [Parameter]
    public ButtonLayout Layout { get; set; } = ButtonPreset.Default.Layout;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public string? AriaLabel { get; set; } = ButtonPreset.Default.Texts.AriaLabel;

    [Parameter]
    public TParam? Value { get; set; }

    [Parameter]
    public EventCallback<TParam?> OnClick { get; set; }

    private ComponentTypography EffectiveTypography => new()
    {
        Size = TextSize,
        Weight = TextWeight,
        Font = Font
    };

    private ComponentTypography EffectiveDetailTypography => new()
    {
        Size = DetailSize,
        Weight = DetailWeight,
        Font = DetailFont ?? Font
    };

    private bool HasText => !string.IsNullOrWhiteSpace(Text) || !string.IsNullOrWhiteSpace(Detail);

    private string? AccessibleLabel => AriaLabel ?? (HasText ? null : Icon is { } icon ? UIDefaultTexts.Icons.Label(icon) : null);

    private string ButtonClass =>
        $"prlab-button{(HasText ? "" : " icon-only")}{(FullWidth ? " full-width" : "")}" +
        $"{(ContentAlignment == ButtonContentAlignment.Start ? " align-start" : "")}{(Layout == ButtonLayout.QuickAction ? " quick-action" : "")}";

    private string ContentClass => Icon is null ? "button-content" :
        $"button-content{(IconPosition == ButtonIconPosition.Leading ? " icon-leading" : " icon-trailing")}";

    private string TokenStyle => CssStyleHelper.Build(
        ("--button-color", ColorTokenMapper.GetCssValue(Color)),
        ("--button-background", ColorTokenMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--button-hover-text-color", ColorTokenMapper.GetCssValueOrDefault(HoverTextColor, "initial")),
        ("--button-hover-icon-color", ColorTokenMapper.GetCssValueOrDefault(HoverIconColor, "initial")),
        ("--button-hover-background-color", ColorTokenMapper.GetCssValueOrDefault(HoverBackgroundColor, "initial")),
        ("--button-click-text-color", ColorTokenMapper.GetCssValueOrDefault(ClickTextColor, "initial")),
        ("--button-click-icon-color", ColorTokenMapper.GetCssValueOrDefault(ClickIconColor, "initial")),
        ("--button-click-background-color", ColorTokenMapper.GetCssValueOrDefault(ClickBackgroundColor, "initial")),
        ("--button-border", ColorTokenMapper.GetCssValueOrDefault(BorderColor)),
        ("--button-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--button-height", BaseSizeMapper.GetCssValue(Height)),
        ("--button-width", Width is { } width ? BaseSizeMapper.GetCssValue(width) : "auto"));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var effectivePreset = Preset;
        if (parameters.TryGetValue<ButtonPreset?>(nameof(Preset), out var preset))
        {
            effectivePreset = preset;
            ApplyPreset(preset ?? ButtonPreset.Default);
        }

        if (parameters.TryGetValue<ButtonTexts?>(nameof(Texts), out var texts))
        {
            ApplyTexts(texts ?? (effectivePreset ?? ButtonPreset.Default).Texts);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(Colors), out var colors))
        {
            ApplyColors(colors ?? (effectivePreset ?? ButtonPreset.Default).Colors);
        }

        if (parameters.TryGetValue<InteractionColors?>(nameof(InteractionColors), out var interactionColors))
        {
            ApplyInteractionColors(interactionColors ?? (effectivePreset ?? ButtonPreset.Default).InteractionColors);
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(Dimensions), out var dimensions))
        {
            ApplyDimensions(dimensions ?? (effectivePreset ?? ButtonPreset.Default).Dimensions);
        }

        if (parameters.TryGetValue<ComponentTypography?>(nameof(Typography), out var typography))
        {
            ApplyTypography(typography ?? (effectivePreset ?? ButtonPreset.Default).Typography);
        }

        if (parameters.TryGetValue<ComponentTypography?>(nameof(DetailTypography), out var detailTypography))
        {
            ApplyDetailTypography(detailTypography ?? (effectivePreset ?? ButtonPreset.Default).DetailTypography);
        }

        // The existing Font parameter applies to both text roles unless DetailFont is explicitly supplied.
        if (parameters.TryGetValue<TextFont>(nameof(Font), out _))
        {
            DetailFont = null;
        }

        return base.SetParametersAsync(parameters);
    }

    private void ApplyPreset(ButtonPreset preset)
    {
        ApplyColors(preset.Colors);
        ApplyInteractionColors(preset.InteractionColors);
        ApplyDimensions(preset.Dimensions);
        ApplyTexts(preset.Texts);
        Icon = preset.Icon;
        IconPosition = preset.IconPosition;
        ApplyTypography(preset.Typography);
        ApplyDetailTypography(preset.DetailTypography);
        FullWidth = preset.FullWidth;
        ContentAlignment = preset.ContentAlignment;
        Layout = preset.Layout;
        Disabled = preset.Disabled;
        Texts = null;
    }

    private void ApplyTexts(ButtonTexts texts)
    {
        Text = texts.Text;
        Detail = texts.Detail;
        AriaLabel = texts.AriaLabel;
    }

    private Task HandleClick() => Disabled ? Task.CompletedTask : OnClick.InvokeAsync(Value);

    private void ApplyColors(ComponentColors style)
    {
        Color = style.TextColor;
        IconColor = style.IconColor;
        BackgroundColor = style.BackgroundColor;
        BorderColor = style.BorderColor;
        DetailColor = style.DetailColor;
    }

    private void ApplyInteractionColors(InteractionColors style)
    {
        HoverTextColor = style.HoverTextColor;
        HoverIconColor = style.HoverIconColor;
        HoverBackgroundColor = style.HoverBackgroundColor;
        ClickTextColor = style.ClickTextColor;
        ClickIconColor = style.ClickIconColor;
        ClickBackgroundColor = style.ClickBackgroundColor;
    }

    private void ApplyDimensions(ComponentDimensions style)
    {
        Radius = style.Radius;
        Height = style.Height;
        Width = style.Width;
    }

    private void ApplyTypography(ComponentTypography typography)
    {
        TextSize = typography.Size;
        TextWeight = typography.Weight;
        Font = typography.Font;
    }

    private void ApplyDetailTypography(ComponentTypography typography)
    {
        DetailSize = typography.Size;
        DetailWeight = typography.Weight;
        DetailFont = typography.Font;
    }
}
