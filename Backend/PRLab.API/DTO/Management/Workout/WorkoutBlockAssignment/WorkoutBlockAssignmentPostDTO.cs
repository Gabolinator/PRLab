using PRLab.API.DTO.Management.Workout.WorkoutBlock;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

public sealed record WorkoutBlockAssignmentPostDTO
{
    public Guid? WorkoutBlockId { get; init; }
    public WorkoutBlockPostDTO? Block { get; init; }
    public int? Sequence { get; init; }
}
