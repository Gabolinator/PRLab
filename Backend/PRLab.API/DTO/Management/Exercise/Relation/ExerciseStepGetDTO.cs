using PRLab.API.DTO.Shared.Movement;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.DTO.Management.Movement;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.API.DTO.Management.Exercise.Relation;

public sealed record ExerciseStepGetDTO(
    Guid Id,
    int Sequence,
    MovementSummaryDTO Movement,
    WorkTargetGetDTO Target,
    LoadTargetGetDTO LoadTarget,
    RestTargetGetDTO RestBetweenReps,
    RestTargetGetDTO TransitionAfterBlock,
    RepExecutionDetailsDTO ExecutionDetails,
    IReadOnlyList<EquipmentConfigurationDTO> EquipmentConfigurations,
    IReadOnlyList<AssistanceConfiguration> AssistanceConfigurations,
    LateralityExecution? SideExecution = null,
    IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementTarget>? MeasurementTargets = null);
