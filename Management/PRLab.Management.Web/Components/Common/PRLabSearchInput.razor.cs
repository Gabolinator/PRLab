using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Common.Localization;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabSearchInput
{
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    [Parameter]
    public string Placeholder { get; set; } = ManagementLabels.Messages.SearchPlaceholder;

    [Parameter]
    public int DebounceInterval { get; set; } = 300;

    [Parameter]
    public bool Disabled { get; set; }
}
