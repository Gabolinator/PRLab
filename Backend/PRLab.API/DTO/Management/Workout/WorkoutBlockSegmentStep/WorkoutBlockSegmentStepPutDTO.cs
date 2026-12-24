using System.ComponentModel.DataAnnotations;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Rest;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;

public sealed record WorkoutBlockSegmentStepPutDTO
{
    public Guid? Id { get; init; }
    public required WorkoutStepKind StepKind { get; init; }
    [Range(1, int.MaxValue)]
    public required int Sequence { get; init; }
    public Guid? ExerciseId { get; init; }
    public WorkoutStepPrescriptionPutDTO? Prescription { get; init; }
    public RestTarget? Rest { get; init; }
    [StringLength(1000)]
    public string? Notes { get; init; }
}
