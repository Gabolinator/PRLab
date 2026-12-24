using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutStepFields
{
    [Parameter, EditorRequired] public WorkoutBlockSegmentStepPutDTO Step { get; set; } = default!;
    [Parameter] public RestTarget? SegmentRest { get; set; }

    private static readonly WorkoutStepKind[] SupportedKinds =
        [WorkoutStepKind.Exercise, WorkoutStepKind.Rest, WorkoutStepKind.Instruction];

    private IEnumerable<(Guid Id, string Name)> ExerciseOptions => Editor.Exercises.Select(exercise => (exercise.Id, exercise.Name));
    private ExerciseGetDTO? SelectedExercise => Editor.Exercises.FirstOrDefault(exercise => exercise.Id == Step.ExerciseId);

    private void ChangeKind(WorkoutStepKind kind)
    {
        Step.StepKind = kind;
        if (kind != WorkoutStepKind.Exercise)
        {
            Step.ExerciseId = null;
            Step.Prescription = null;
        }
        else
        {
            Step.Prescription ??= new WorkoutStepPrescriptionPutDTO();
        }

        Step.Rest = kind == WorkoutStepKind.Rest
            ? Step.Rest ?? new RestTarget { Policy = RestPolicy.Fixed, Seconds = 30 }
            : null;
    }

    private void ChangeExercise(Guid? id)
    {
        if (Step.ExerciseId == id) return;
        Step.ExerciseId = id;
        if (Step.Prescription is not { } prescription) return;

        // These overrides refer to steps of the previously selected exercise.
        prescription.EquipmentConfigurationOverrides = (prescription.EquipmentConfigurationOverrides ?? [])
            .Where(item => item.ExerciseStepId is null).ToList();
        prescription.ExecutionOverrides = new List<RepExecutionOverride>();
        prescription.AssistanceOverrides = new List<WorkoutAssistanceOverride>();
    }
}
