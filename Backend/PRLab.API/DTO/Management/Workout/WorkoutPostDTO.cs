using System.ComponentModel.DataAnnotations;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Prescription.Common;

namespace PRLab.API.DTO.Management.Workout;

public sealed record WorkoutPostDTO
{
    [Required, StringLength(200)]
    public required string Name { get; init; }

    public DescriptionPostDTO? Description { get; init; }

    public EstimatedDuration? EstimatedDuration { get; init; }

    public IReadOnlyList<WorkoutBlockAssignmentPostDTO> Blocks { get; init; } = [];

    public VisibilityScope? Visibility { get; init; }
}
