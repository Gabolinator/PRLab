using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabExpansionControls
{
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback<bool> ExpandedChanged { get; set; }
}
