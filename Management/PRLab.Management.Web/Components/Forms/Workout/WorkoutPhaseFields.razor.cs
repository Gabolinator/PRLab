using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutPhaseFields
{
    [Parameter, EditorRequired] public RepPhaseExecutionDetails Phase { get; set; } = default!;
}
