using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models;

namespace PRLab.UI.Components;

public partial class ButtonComponent<TParam>
{
    [Parameter]
    public string Text { get; set; } = string.Empty;

    [Parameter]
    public string? Detail { get; set; }

    [Parameter]
    public BaseColor? DetailColor { get; set; }

    [Parameter]
    public Icon? Icon { get; set; }

    [Parameter]
    public ButtonIconPosition IconPosition { get; set; } = ButtonIconPosition.Leading;

    [Parameter]
    public BaseColor Color { get; set; } = BaseColor.OnAccent;

    [Parameter]
    public BaseColor? IconColor { get; set; }

    [Parameter]
    public BaseColor? BackgroundColor { get; set; } = BaseColor.Accent;

    [Parameter]
    public BaseColor? BorderColor { get; set; }

    [Parameter]
    public BaseRadius Radius { get; set; } = BaseRadius.Radius28;

    [Parameter]
    public BaseHeight Height { get; set; } = BaseHeight.Height56;

    [Parameter]
    public TextSize TextSize { get; set; } = TextSize.Size16;

    [Parameter]
    public TextWeight TextWeight { get; set; } = TextWeight.SemiBold;

    [Parameter]
    public TextSize DetailSize { get; set; } = TextSize.Size10;

    [Parameter]
    public TextWeight DetailWeight { get; set; } = TextWeight.Medium;

    [Parameter]
    public TextFont Font { get; set; } = TextFont.InterTight;

    [Parameter]
    public bool FullWidth { get; set; }

    [Parameter]
    public ButtonContentAlignment ContentAlignment { get; set; } = ButtonContentAlignment.Center;

    [Parameter]
    public ButtonLayout Layout { get; set; } = ButtonLayout.Standard;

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
        ("--button-border", BaseColorMapper.GetCssValueOrDefault(BorderColor)),
        ("--button-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--button-height", BaseHeightMapper.GetCssValue(Height)));

    private Task HandleClick() => Disabled ? Task.CompletedTask : OnClick.InvokeAsync(Value);
}
