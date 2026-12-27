using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutIntentFields
{
    [Parameter] public bool ShowMeasurements { get; set; } = true;
    [Parameter, EditorRequired] public WorkIntentPrescription Intent { get; set; } = default!;
}
