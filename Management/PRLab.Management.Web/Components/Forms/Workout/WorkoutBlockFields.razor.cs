using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutBlockFields
{
    [Parameter, EditorRequired] public WorkoutBlockAssignmentPutDTO Assignment { get; set; } = default!;

    private ICollection<WorkoutBlockSegmentPutDTO> Segments =>
        Assignment.Block!.Segments ??= new List<WorkoutBlockSegmentPutDTO>();

    private string? ExistingBlockName => Editor.Workouts.SelectMany(workout => workout.Blocks)
        .Select(assignment => assignment.Block).FirstOrDefault(block => block.Id == Assignment.WorkoutBlockId)?.Name
        ?? Assignment.WorkoutBlockId?.ToString();

    private static string SegmentTitle(WorkoutBlockSegmentPutDTO segment) =>
        string.IsNullOrWhiteSpace(segment.Name) ? "New segment" : segment.Name;

    private static WorkoutBlockSegmentPutDTO NewSegment() => new()
    {
        Name = string.Empty, WorkMode = WorkMode.FixedWork, ScoreType = WorkoutScoreType.Completed,
        Intent = new WorkIntentPrescription { WorkIntent = WorkIntent.Normal }, Steps = new List<WorkoutBlockSegmentStepPutDTO>()
    };
}
