using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutInheritedPrescription
{
    [Parameter] public bool ExpandedByDefault { get; set; }
    [Parameter] public ExerciseGetDTO? Exercise { get; set; }
    [Parameter] public IReadOnlyCollection<MovementGetDTO> Movements { get; set; } = [];
    [Parameter] public IReadOnlyCollection<EquipmentGetDTO> Equipment { get; set; } = [];
    [Parameter] public IReadOnlyCollection<ExerciseGetDTO> Exercises { get; set; } = [];
}
