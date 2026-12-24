using PRLab.API.DTO.Management.Workout.WorkoutBlock;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

public sealed record WorkoutBlockAssignmentPutDTO
{
    public Guid? Id { get; init; }
    public Guid? WorkoutBlockId { get; init; }
    public WorkoutBlockPutDTO? Block { get; init; }
    public required int Sequence { get; init; }
}
