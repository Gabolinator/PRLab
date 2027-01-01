using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class CardComponent
{
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public CardPreset? Preset { get; set; }
    [Parameter] public CardStyle? Style { get; set; }
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    private CardStyle EffectiveStyle => Style ?? Preset?.Style ?? CardPreset.Default.Style;

    private string TokenStyle => CssStyleHelper.Build(
        ("--card-background", ColorTokenMapper.GetCssValueOrDefault(EffectiveStyle.Colors.BackgroundColor)),
        ("--card-foreground", ColorTokenMapper.GetCssValue(EffectiveStyle.Colors.TextColor)),
        ("--card-border", ColorTokenMapper.GetCssValueOrDefault(EffectiveStyle.Colors.BorderColor)),
        ("--card-radius", BaseRadiusMapper.GetCssValue(EffectiveStyle.Radius)),
        ("--card-padding", EffectiveStyle.Padding is { } padding ? BaseSizeMapper.GetCssValue(padding) : "0"),
        ("--card-gap", EffectiveStyle.Gap is { } gap ? BaseSizeMapper.GetCssValue(gap) : "0"),
        ("--card-border-width", EffectiveStyle.BorderWidth switch
        {
            CardBorderWidth.Thin => "var(--border-width-1)",
            CardBorderWidth.Thick => "var(--border-width-2)",
            _ => "0"
        }),
        ("--card-border-style", EffectiveStyle.BorderStyle.ToString().ToLowerInvariant()));
}
