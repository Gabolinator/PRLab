using PRLab.UI.Content;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

namespace PRLab.UI.Components.Base;

public partial class IconComponent
{
    [Parameter, EditorRequired]
    public IconType Value { get; set; }

    [Parameter]
    public ColorToken? Color { get; set; }

    [Parameter]
    public string? AriaLabel { get; set; }

    private string AccessibleLabel => AriaLabel ?? UIDefaultTexts.Icons.Label(Value);

    private MarkupString Svg => new(IconMapper.GetSvg(Value));

    private string TokenStyle => CssStyleHelper.Build(
        ("--icon-color", ColorTokenMapper.GetCssValueOrDefault(Color, "black")));
}
