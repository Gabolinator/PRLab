using PRLab.ApiClient.Management;
using PRLab.Management.Web.Config;

namespace PRLab.Management.Web.Models.Forms.Workout;

public sealed record WorkoutEditorContext(
    bool Disabled,
    Action Notify,
    IReadOnlyCollection<ExerciseGetDTO> Exercises,
    IReadOnlyCollection<MovementGetDTO> Movements,
    IReadOnlyCollection<EquipmentGetDTO> Equipment,
    IReadOnlyCollection<WorkoutGetDTO> Workouts)
{
    public Func<Guid?, IReadOnlyList<WorkoutReviewDiagnostic>>? ReviewDiagnostics { get; init; }
    public WorkoutFormExpansionOptions ExpansionDefaults { get; init; } = new();
}
