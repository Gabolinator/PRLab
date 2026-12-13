using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Exercise.Relation;

using PRLab.Domain.Model.Value;

public sealed record ExerciseStepPostDTO
{
    public IReadOnlyList<EquipmentConfigurationDTO>? EquipmentConfigurations { get; init; }
    public IReadOnlyList<AssistanceConfiguration>? AssistanceConfigurations { get; init; }

    public required MovementId MovementId { get; init; }

    public required int Sequence { get; init; }

    public required WorkTargetPostDTO Target { get; init; }

    public LoadTargetPostDTO? LoadTarget { get; init; }

    public RestTargetPostDTO? RestBetweenReps { get; init; }

    public RestTargetPostDTO? TransitionAfterStep { get; init; }

    public RepExecutionDetailsDTO? ExecutionDetails { get; init; }
}
