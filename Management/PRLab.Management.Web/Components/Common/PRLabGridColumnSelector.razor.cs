using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Models.DataGrid;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabGridColumnSelector
{
    private bool isOpen;

    [Parameter, EditorRequired]
    public IReadOnlyList<GridColumnOption> Options { get; set; } = [];

    [Parameter]
    public EventCallback<IReadOnlyCollection<string>> OnSelectionChanged { get; set; }

    [Parameter]
    public EventCallback OnRestoreDefaults { get; set; }

    private IReadOnlyCollection<string> SelectedKeys => Options.Where(column => column.IsVisible)
        .Select(column => column.Key).ToArray();

    private void Toggle() => isOpen = !isOpen;

    private void Close() => isOpen = false;

    private Task SelectionChangedAsync(IReadOnlyCollection<string> values) => OnSelectionChanged.InvokeAsync(values);

    private Task RestoreAsync() => OnRestoreDefaults.InvokeAsync();
}
