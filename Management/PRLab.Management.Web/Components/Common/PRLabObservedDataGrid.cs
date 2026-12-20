using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace PRLab.Management.Web.Components.Common;

// Native column controls rerender their owning grid without rerendering the wrapper.
public sealed class PRLabObservedDataGrid<T> : MudDataGrid<T>
{
    [Parameter]
    public Func<Task>? OnRendered { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (OnRendered is not null)
        {
            await OnRendered();
        }
    }
}
