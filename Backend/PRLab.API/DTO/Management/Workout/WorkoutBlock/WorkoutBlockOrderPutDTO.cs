using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlock;

public sealed record WorkoutBlockOrderPutDTO
{
    public required IReadOnlyList<WorkoutBlockAssignmentOrderPutDTO> Blocks { get; init; }
}