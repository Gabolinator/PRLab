using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.API.DTO.Management.Exercise.Relation;

using PRLab.Domain.Model.Value;

public sealed record ExerciseStepPostDTO
{
    public IReadOnlyList<EquipmentConfigurationDTO>? EquipmentConfigurations { get; init; }
    public IReadOnlyList<AssistanceConfiguration>? AssistanceConfigurations { get; init; }

    public required Guid MovementId { get; init; }

    public required int Sequence { get; init; }

    public required WorkTargetPostDTO Target { get; init; }
    public LateralityExecution? SideExecution { get; init; }
    public IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementTarget>? MeasurementTargets { get; init; }

    public LoadTargetPostDTO? LoadTarget { get; init; }

    public RestTargetPostDTO? RestBetweenReps { get; init; }

    public RestTargetPostDTO? TransitionAfterStep { get; init; }

    public RepExecutionDetailsDTO? ExecutionDetails { get; init; }
}
