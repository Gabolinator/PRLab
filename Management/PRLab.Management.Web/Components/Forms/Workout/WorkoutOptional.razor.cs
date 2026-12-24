using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutOptional<T> where T : class
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter] public T? Value { get; set; }
    [Parameter] public EventCallback<T?> ValueChanged { get; set; }
    [Parameter, EditorRequired] public Func<T> Create { get; set; } = default!;
    [Parameter, EditorRequired] public RenderFragment<T> ChildContent { get; set; } = default!;

    private async Task ToggleAsync(bool enabled)
    {
        await ValueChanged.InvokeAsync(enabled ? Value ?? Create() : null);
        Notify();
    }
}
