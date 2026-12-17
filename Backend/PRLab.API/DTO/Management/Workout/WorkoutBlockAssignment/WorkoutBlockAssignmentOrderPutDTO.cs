
namespace PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

public sealed record WorkoutBlockAssignmentOrderPutDTO
{
    public required Guid AssignmentId { get; init; }

    public required int Sequence { get; init; }
}