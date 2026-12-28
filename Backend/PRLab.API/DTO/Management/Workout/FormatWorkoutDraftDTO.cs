using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.Domain.Model.Value.Prescription.Common;

namespace PRLab.API.DTO.Management.Workout;

public sealed record WorkoutDraftDTO(string? Name, string? Description, EstimatedDuration? EstimatedDuration,
    [property: ValidateNever] IReadOnlyList<WorkoutBlockAssignmentPutDTO> Blocks);

public sealed record FormatWorkoutDraftDTO(WorkoutDraftDTO Workout, string Format);
