using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Components.Base;

public partial class ButtonComponent<TParam>
{
    [Parameter]
    public ButtonPreset? Preset { get; set; }

    [Parameter]
    public string? Text { get; set; } = ButtonPreset.Default.Text;

    [Parameter]
    public string? Detail { get; set; }

    [Parameter]
    public BaseColor? DetailColor { get; set; }

    [Parameter]
    public Icon? Icon { get; set; }

    [Parameter]
    public ButtonIconPosition IconPosition { get; set; } = ButtonPreset.Default.IconPosition;

    [Parameter]
    public BaseColor Color { get; set; } = ButtonPreset.Default.Color;

    [Parameter]
    public BaseColor? IconColor { get; set; }

    [Parameter]
    public BaseColor? BackgroundColor { get; set; } = ButtonPreset.Default.BackgroundColor;

    [Parameter]
    public BaseColor? HoverTextColor { get; set; }

    [Parameter]
    public BaseColor? HoverIconColor { get; set; }

    [Parameter]
    public BaseColor? HoverBackgroundColor { get; set; }

    [Parameter]
    public BaseColor? ClickTextColor { get; set; }

    [Parameter]
    public BaseColor? ClickIconColor { get; set; }

    [Parameter]
    public BaseColor? ClickBackgroundColor { get; set; }

    [Parameter]
    public BaseColor? BorderColor { get; set; }

    [Parameter]
    public BaseRadius Radius { get; set; } = ButtonPreset.Default.Radius;

    [Parameter]
    public BaseHeight Height { get; set; } = ButtonPreset.Default.Height;

    [Parameter]
    public BaseWidth? Width { get; set; }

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
    public bool FullWidth { get; set; }

    [Parameter]
    public ButtonContentAlignment ContentAlignment { get; set; } = ButtonPreset.Default.ContentAlignment;

    [Parameter]
    public ButtonLayout Layout { get; set; } = ButtonPreset.Default.Layout;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public TParam? Value { get; set; }

    [Parameter]
    public EventCallback<TParam?> OnClick { get; set; }

    private bool HasText => !string.IsNullOrWhiteSpace(Text) || !string.IsNullOrWhiteSpace(Detail);

    private string? AccessibleLabel => AriaLabel ?? (HasText ? null : Icon?.ToString());

    private string ButtonClass =>
        $"prlab-button{(HasText ? "" : " icon-only")}{(FullWidth ? " full-width" : "")}" +
        $"{(ContentAlignment == ButtonContentAlignment.Start ? " align-start" : "")}{(Layout == ButtonLayout.QuickAction ? " quick-action" : "")}";

    private string ContentClass => Icon is null ? "button-content" :
        $"button-content{(IconPosition == ButtonIconPosition.Leading ? " icon-leading" : " icon-trailing")}";

    private string TokenStyle => CssStyleHelper.Build(
        ("--button-color", BaseColorMapper.GetCssValue(Color)),
        ("--button-background", BaseColorMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--button-hover-text-color", BaseColorMapper.GetCssValueOrDefault(HoverTextColor, "initial")),
        ("--button-hover-icon-color", BaseColorMapper.GetCssValueOrDefault(HoverIconColor, "initial")),
        ("--button-hover-background-color", BaseColorMapper.GetCssValueOrDefault(HoverBackgroundColor, "initial")),
        ("--button-click-text-color", BaseColorMapper.GetCssValueOrDefault(ClickTextColor, "initial")),
        ("--button-click-icon-color", BaseColorMapper.GetCssValueOrDefault(ClickIconColor, "initial")),
        ("--button-click-background-color", BaseColorMapper.GetCssValueOrDefault(ClickBackgroundColor, "initial")),
        ("--button-border", BaseColorMapper.GetCssValueOrDefault(BorderColor)),
        ("--button-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--button-height", BaseHeightMapper.GetCssValue(Height)),
        ("--button-width", Width is { } width ? BaseWidthMapper.GetCssValue(width) : "auto"));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue<ButtonPreset?>(nameof(Preset), out var preset))
        {
            ApplyPreset(preset ?? ButtonPreset.Default);
        }

        return base.SetParametersAsync(parameters);
    }

    private void ApplyPreset(ButtonPreset preset)
    {
        Text = preset.Text;
        Detail = preset.Detail;
        DetailColor = preset.DetailColor;
        Icon = preset.Icon;
        IconPosition = preset.IconPosition;
        Color = preset.Color;
        IconColor = preset.IconColor;
        BackgroundColor = preset.BackgroundColor;
        HoverTextColor = preset.HoverTextColor;
        HoverIconColor = preset.HoverIconColor;
        HoverBackgroundColor = preset.HoverBackgroundColor;
        ClickTextColor = preset.ClickTextColor;
        ClickIconColor = preset.ClickIconColor;
        ClickBackgroundColor = preset.ClickBackgroundColor;
        BorderColor = preset.BorderColor;
        Radius = preset.Radius;
        Height = preset.Height;
        Width = preset.Width;
        TextSize = preset.TextSize;
        TextWeight = preset.TextWeight;
        DetailSize = preset.DetailSize;
        DetailWeight = preset.DetailWeight;
        Font = preset.Font;
        FullWidth = preset.FullWidth;
        ContentAlignment = preset.ContentAlignment;
        Layout = preset.Layout;
        Disabled = preset.Disabled;
        AriaLabel = preset.AriaLabel;
    }

    private Task HandleClick() => Disabled ? Task.CompletedTask : OnClick.InvokeAsync(Value);
}
