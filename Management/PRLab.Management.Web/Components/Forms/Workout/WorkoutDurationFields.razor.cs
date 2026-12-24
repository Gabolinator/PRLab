using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutDurationFields
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter] public EstimatedDuration? Value { get; set; }
    [Parameter] public EventCallback<EstimatedDuration?> ValueChanged { get; set; }
}
