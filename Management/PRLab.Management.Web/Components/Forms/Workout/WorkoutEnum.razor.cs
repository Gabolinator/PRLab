using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutEnum<T>
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter] public T Value { get; set; } = default!;
    [Parameter] public EventCallback<T> ValueChanged { get; set; }
    [Parameter] public IEnumerable<T>? Options { get; set; }
    [Parameter] public bool Clearable { get; set; }

    private IEnumerable<T> Choices => Options ?? Enum.GetValues(Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)).Cast<T>();

    private async Task ChangeAsync(T value)
    {
        await ValueChanged.InvokeAsync(value);
        Notify();
    }
}
