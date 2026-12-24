using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Models.Forms.Workout;

public sealed record WorkoutEditorContext(
    bool Disabled,
    Action Notify,
    IReadOnlyCollection<ExerciseGetDTO> Exercises,
    IReadOnlyCollection<MovementGetDTO> Movements,
    IReadOnlyCollection<EquipmentGetDTO> Equipment,
    IReadOnlyCollection<WorkoutGetDTO> Workouts);
