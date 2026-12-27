using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutFingerprinting.Canonical.V1;

internal sealed record CanonicalExercise(
    [property: JsonPropertyOrder(0)] IReadOnlyList<CanonicalEquipment> Equipment,
    [property: JsonPropertyOrder(1)] IReadOnlyList<CanonicalComponent> Components);

internal sealed record CanonicalComponent(
    [property: JsonPropertyOrder(0)] Guid MovementId,
    [property: JsonPropertyOrder(1)] MovementTechnique? Technique,
    [property: JsonPropertyOrder(2)] MovementLaterality Laterality,
    [property: JsonPropertyOrder(3)] CanonicalWork? Work,
    [property: JsonPropertyOrder(4)] CanonicalLoad? Load,
    [property: JsonPropertyOrder(5)] CanonicalRest? RestBetweenReps,
    [property: JsonPropertyOrder(6)] CanonicalRest? Transition,
    [property: JsonPropertyOrder(7)] IReadOnlyList<CanonicalEquipment> Equipment,
    [property: JsonPropertyOrder(8)] IReadOnlyList<IReadOnlyList<Guid>> RequiredAlternatives,
    [property: JsonPropertyOrder(9)] CanonicalExecution Execution,
    [property: JsonPropertyOrder(10)] IReadOnlyList<CanonicalAssistance> Assistance,
    [property: JsonPropertyOrder(11), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LateralityExecution? SideExecution = null,
    [property: JsonPropertyOrder(12), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<CanonicalMeasurement>? Measurements = null);

internal sealed record CanonicalExecution(
    [property: JsonPropertyOrder(0)] CanonicalPhase? Eccentric,
    [property: JsonPropertyOrder(1)] CanonicalPhase? Concentric,
    [property: JsonPropertyOrder(2)] IReadOnlyList<CanonicalPositionExecution> Positions,
    [property: JsonPropertyOrder(3)] string? Intent);

internal sealed record CanonicalPhase(
    [property: JsonPropertyOrder(0)] RepPhaseExecutionIntent? Intent,
    [property: JsonPropertyOrder(1)] int? DurationSeconds);

internal sealed record CanonicalPositionExecution(
    [property: JsonPropertyOrder(0)] Guid PositionId,
    [property: JsonPropertyOrder(1)] RepPositionExecutionIntent Intent,
    [property: JsonPropertyOrder(2)] int? DurationSeconds);

internal sealed record CanonicalEquipment(
    [property: JsonPropertyOrder(0)] Guid EquipmentId,
    [property: JsonPropertyOrder(1)] int? Quantity,
    [property: JsonPropertyOrder(2)] EquipmentUsage? Usage,
    [property: JsonPropertyOrder(3)] CanonicalEquipmentMeasurement? Measurement);

internal sealed record CanonicalEquipmentMeasurement(
    [property: JsonPropertyOrder(0)] EquipmentConfigurationType Type,
    [property: JsonPropertyOrder(1)] EquipmentMeasurementUnit Unit,
    [property: JsonPropertyOrder(2)] string Value);

internal sealed record CanonicalAssistance(
    [property: JsonPropertyOrder(0)] AssistanceMechanism Mechanism,
    [property: JsonPropertyOrder(1)] AssistanceEffect Effect,
    [property: JsonPropertyOrder(2)] Guid? EquipmentId,
    [property: JsonPropertyOrder(3)] string? Instructions);
