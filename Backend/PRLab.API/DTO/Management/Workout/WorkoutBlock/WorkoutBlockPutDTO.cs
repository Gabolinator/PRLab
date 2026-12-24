using System.ComponentModel.DataAnnotations;
using PRLab.API.DTO.Management.Workout.WorkoutSegments;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlock;

public sealed record WorkoutBlockPutDTO
{
    [Required, StringLength(200, MinimumLength = 2)]
    public required string Name { get; init; }
    public required WorkoutBlockType BlockType { get; init; }
    public required BlockRepeatPrescription RepeatPrescription { get; init; }
    public VisibilityScope? Visibility { get; init; }
    [System.ComponentModel.Description("Omitted or null preserves segments; an empty array clears them; a non-empty array replaces them. Retain segment identifiers for updates.")]
    public IReadOnlyList<WorkoutBlockSegmentPutDTO>? Segments { get; init; }
}


