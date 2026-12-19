using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabDetailActions
{
    [Parameter, EditorRequired]
    public string BackHref { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public EventCallback OnEdit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnDelete { get; set; }

    [Parameter]
    public bool IsBusy { get; set; }

    [Parameter]
    public bool DeleteDisabled { get; set; }
}
