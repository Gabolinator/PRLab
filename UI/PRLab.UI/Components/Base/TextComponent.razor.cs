using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class TextComponent
{
    [Parameter, EditorRequired]
    public string Text { get; set; } = string.Empty;

    [Parameter]
    public ComponentTypography? Typography { get; set; }

    [Parameter]
    public TextSize Size { get; set; } = TextSize.Size14;

    [Parameter]
    public TextWeight Weight { get; set; } = TextWeight.Regular;

    [Parameter]
    public TextFont Font { get; set; } = TextFont.InterTight;

    [Parameter]
    public ColorToken Color { get; set; } = SemanticColor.Foreground;

    private string TokenStyle => CssStyleHelper.Build(
        ("--text-size", TextSizeMapper.GetCssValue(Size)),
        ("--text-weight", TextWeightMapper.GetCssValue(Weight)),
        ("--text-font", TextFontMapper.GetCssValue(Font)),
        ("--text-color", ColorTokenMapper.GetCssValue(Color)));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue<ComponentTypography?>(nameof(Typography), out var typography))
        {
            var style = typography ?? new ComponentTypography();
            Size = style.Size;
            Weight = style.Weight;
            Font = style.Font;
        }

        return base.SetParametersAsync(parameters);
    }
}
