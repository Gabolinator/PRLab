using Microsoft.AspNetCore.Components;
using PRLab.UI.Mappers;
using PRLab.UI.Models;

namespace PRLab.UI.Components;

public partial class IconComponent
{
    [Parameter, EditorRequired]
    public Icon Value { get; set; }

    [Parameter]
    public BaseColor? Color { get; set; }

    private MarkupString Svg => new(IconMapper.GetSvg(Value));

    private string TokenStyle =>
        $"--icon-color: {(Color is { } color ? BaseColorMapper.GetCssValue(color) : "black")};";
}
