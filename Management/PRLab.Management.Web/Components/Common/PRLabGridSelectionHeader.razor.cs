using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabGridSelectionHeader<T>
{
    [Parameter]
    public IReadOnlyCollection<T> Items { get; set; } = [];

    [Parameter]
    public IReadOnlySet<T> SelectedItems { get; set; } = new HashSet<T>();

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public string AriaLabel { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<bool> OnToggle { get; set; }

    [Parameter]
    public Func<Task>? OnRendered { get; set; }

    private bool? SelectionState
    {
        get
        {
            var selectedCount = Items.Count(SelectedItems.Contains);
            if (selectedCount == 0)
            {
                return false;
            }

            return selectedCount == Items.Count ? true : null;
        }
    }

    protected override Task OnAfterRenderAsync(bool firstRender) => OnRendered?.Invoke() ?? Task.CompletedTask;

    private Task SelectionChangedAsync(bool? value) => OnToggle.InvokeAsync(value == true);
}
