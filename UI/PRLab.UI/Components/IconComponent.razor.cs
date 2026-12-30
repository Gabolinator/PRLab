using Microsoft.AspNetCore.Components;
using PRLab.UI.Mappers;

namespace PRLab.UI.Components;

public partial class IconComponent
{
    [Parameter, EditorRequired]
    public Models.Icon Value { get; set; }

    private string Path => IconMapper.GetPath(Value);
}
