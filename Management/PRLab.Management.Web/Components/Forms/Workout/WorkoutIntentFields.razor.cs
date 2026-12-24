using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutIntentFields
{
    [Parameter, EditorRequired] public WorkIntentPrescription Intent { get; set; } = default!;
}
