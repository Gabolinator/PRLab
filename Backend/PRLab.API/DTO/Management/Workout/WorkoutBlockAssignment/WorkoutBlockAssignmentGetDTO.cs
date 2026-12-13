using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;

public sealed record WorkoutBlockAssignmentGetDTO(
    WorkoutBlockAssignmentId Id,
    int Sequence,
    WorkoutBlockGetDTO Block);