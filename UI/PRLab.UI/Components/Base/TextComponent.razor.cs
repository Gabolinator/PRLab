using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Components.Base;

public partial class TextComponent
{
    [Parameter, EditorRequired]
    public string Text { get; set; } = string.Empty;

    [Parameter]
    public TextSize Size { get; set; } = TextSize.Size14;

    [Parameter]
    public TextWeight Weight { get; set; } = TextWeight.Regular;

    [Parameter]
    public TextFont Font { get; set; } = TextFont.InterTight;

    [Parameter]
    public BaseColor Color { get; set; } = BaseColor.Text;

    private string TokenStyle => CssStyleHelper.Build(
        ("--text-size", TextSizeMapper.GetCssValue(Size)),
        ("--text-weight", TextWeightMapper.GetCssValue(Weight)),
        ("--text-font", TextFontMapper.GetCssValue(Font)),
        ("--text-color", BaseColorMapper.GetCssValue(Color)));
}
