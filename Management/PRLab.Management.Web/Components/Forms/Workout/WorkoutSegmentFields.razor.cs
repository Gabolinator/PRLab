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

    private void ChangeMode(WorkMode mode)
    {
        Segment.WorkMode = mode;
        Segment.IntervalPrescription = mode == WorkMode.Intervals
            ? Segment.IntervalPrescription ?? new IntervalPrescription { Duration = TimeSpan.FromMinutes(1), StartsOnClock = true }
            : null;
    }
}
