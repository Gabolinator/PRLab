using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutStructureDetails
{
    [Parameter, EditorRequired] public WorkoutGetDTO Workout { get; set; } = default!;
}
