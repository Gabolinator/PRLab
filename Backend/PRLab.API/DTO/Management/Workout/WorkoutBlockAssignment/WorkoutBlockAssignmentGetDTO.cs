using PRLab.API.DTO.Management.Workout.WorkoutBlock;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

public sealed record WorkoutBlockAssignmentGetDTO(
    Guid Id,
    int Sequence,
    WorkoutBlockGetDTO Block);