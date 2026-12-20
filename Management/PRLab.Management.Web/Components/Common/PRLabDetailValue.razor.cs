using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabDetailValue
{
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public string? Value { get; set; }
}
