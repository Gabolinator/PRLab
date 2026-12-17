using PRLab.API.DTO.Management.Workout.WorkoutBlock;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

public sealed record WorkoutBlockAssignmentPostDTO
{
    public required Guid WorkoutBlockId { get; init; }
    
    public required WorkoutBlockPostDTO Block { get; init; }

    public int? Sequence { get; init; }
}