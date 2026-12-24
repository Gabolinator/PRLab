using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.Domain.Model.Value.Prescription.Common;

namespace PRLab.API.DTO.Management.Workout;

public sealed class WorkoutPutDTO
{
    [Required, StringLength(200)]
    public required string Name { get; init; }

    private DescriptionPutDTO? description;
    [System.ComponentModel.Description("Omission preserves the description. Explicit null clears the default-language description.")]
    public DescriptionPutDTO? Description
    {
        get => description;
        init { description = value; WasDescriptionProvided = true; }
    }

    private EstimatedDuration? estimatedDuration;
    [System.ComponentModel.Description("Omission preserves the estimated duration. Explicit null clears it.")]
    public EstimatedDuration? EstimatedDuration
    {
        get => estimatedDuration;
        init { estimatedDuration = value; WasEstimatedDurationProvided = true; }
    }

    [System.ComponentModel.Description("Omitted or null preserves assignments; an empty array clears them; a non-empty array replaces them. Retain assignment identifiers to update or reorder existing assignments.")]
    public IReadOnlyList<WorkoutBlockAssignmentPutDTO>? Blocks { get; init; }

    [JsonIgnore] public bool WasDescriptionProvided { get; private set; }
    [JsonIgnore] public bool WasEstimatedDurationProvided { get; private set; }
}
