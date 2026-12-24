using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutSegmentFields
{
    [Parameter, EditorRequired] public WorkoutBlockSegmentPutDTO Segment { get; set; } = default!;

    private ICollection<WorkoutBlockSegmentStepPutDTO> Steps => Segment.Steps ??= new List<WorkoutBlockSegmentStepPutDTO>();

    private static WorkoutBlockSegmentStepPutDTO NewStep() => new()
    {
        StepKind = WorkoutStepKind.Exercise,
        Prescription = new WorkoutStepPrescriptionPutDTO()
    };

    private string StepTitle(WorkoutBlockSegmentStepPutDTO step)
    {
        if (step.StepKind == WorkoutStepKind.Exercise && step.ExerciseId is { } id)
        {
            var name = Editor.Exercises.FirstOrDefault(exercise => exercise.Id == id)?.Name;
            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }
        }

        return step.StepKind.ToString();
    }

    private void ChangeMode(WorkMode mode)
    {
        Segment.WorkMode = mode;
        Segment.IntervalPrescription = mode == WorkMode.Intervals
            ? Segment.IntervalPrescription ?? new IntervalPrescription { Duration = TimeSpan.FromMinutes(1), StartsOnClock = true }
            : null;
    }
}
