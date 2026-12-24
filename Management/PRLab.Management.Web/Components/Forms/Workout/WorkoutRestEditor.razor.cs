using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutRestEditor
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter] public RestTarget? Value { get; set; }
    [Parameter] public EventCallback<RestTarget?> ValueChanged { get; set; }
    [Parameter] public bool Required { get; set; }
    [Parameter] public RestTargetGetDTO? Inherited { get; set; }

    private ExerciseRestFormModel model = new();
    private RestTarget? source;

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(source, Value)) return;
        source = Value;
        model = new ExerciseRestFormModel
        {
            Policy = Value?.Policy ?? RestPolicy.Fixed, Seconds = Value?.Seconds,
            MinimumSeconds = Value?.MinimumSeconds, MaximumSeconds = Value?.MaximumSeconds
        };
    }

    private RestTarget NewRest() => Inherited is { } inherited ? new RestTarget
    {
        Policy = inherited.Policy,
        Seconds = inherited.Seconds,
        MinimumSeconds = inherited.MinimumSeconds,
        MaximumSeconds = inherited.MaximumSeconds
    } : new RestTarget { Policy = RestPolicy.Fixed, Seconds = 30 };

    private async Task UpdateAsync()
    {
        source = new RestTarget
        {
            Policy = model.Policy, Seconds = model.HasSeconds ? model.Seconds : null,
            MinimumSeconds = model.Policy == RestPolicy.Range ? model.MinimumSeconds : null,
            MaximumSeconds = model.Policy == RestPolicy.Range ? model.MaximumSeconds : null
        };
        await ValueChanged.InvokeAsync(source);
        Notify();
    }
}
