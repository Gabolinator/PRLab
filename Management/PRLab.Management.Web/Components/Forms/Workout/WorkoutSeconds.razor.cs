using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutSeconds
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter] public TimeSpan? Value { get; set; }
    [Parameter] public EventCallback<TimeSpan?> ValueChanged { get; set; }

    private static double MaximumSeconds => TimeSpan.MaxValue.TotalSeconds;

    private async Task ChangeAsync(double? seconds)
    {
        var duration = seconds is { } value && double.IsFinite(value)
            ? value >= MaximumSeconds ? TimeSpan.MaxValue : TimeSpan.FromSeconds(Math.Max(0, value))
            : (TimeSpan?)null;
        await ValueChanged.InvokeAsync(duration);
        Notify();
    }
}
