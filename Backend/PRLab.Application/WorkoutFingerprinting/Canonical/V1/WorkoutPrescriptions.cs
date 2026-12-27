using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutFingerprinting.Canonical.V1;

internal sealed record CanonicalPartition(
    [property: JsonPropertyOrder(0)] WorkPartitionStrategy Strategy,
    [property: JsonPropertyOrder(1)] int? RepeatCount,
    [property: JsonPropertyOrder(2)] CanonicalRest? RestBetweenRepeats,
    [property: JsonPropertyOrder(3)] IReadOnlyList<CanonicalRepeat> Repeats);

internal sealed record CanonicalRepeat(
    [property: JsonPropertyOrder(0)] CanonicalWork? Work,
    [property: JsonPropertyOrder(1)] CanonicalLoad? Load,
    [property: JsonPropertyOrder(2)] IReadOnlyList<CanonicalScopedMeasurement> Measurements,
    [property: JsonPropertyOrder(3)] CanonicalRest? Rest,
    [property: JsonPropertyOrder(4)] string? Notes);

internal sealed record CanonicalWork(
    [property: JsonPropertyOrder(0)] WorkTargetType TargetType,
    [property: JsonPropertyOrder(1)] WorkTargetScope Scope,
    [property: JsonPropertyOrder(2)] string Value);

internal sealed record CanonicalLoad(
    [property: JsonPropertyOrder(0)] LoadTargetType Type,
    [property: JsonPropertyOrder(1)] LoadUnit? Unit,
    [property: JsonPropertyOrder(2)] string? Value,
    [property: JsonPropertyOrder(3)] int? ReferenceRepMax,
    [property: JsonPropertyOrder(4)] CanonicalLoadReference? Reference);

internal sealed record CanonicalLoadReference(
    [property: JsonPropertyOrder(0)] LoadReferenceKind Kind,
    [property: JsonPropertyOrder(1)] Guid? ExerciseId,
    [property: JsonPropertyOrder(2)] Guid? MovementId,
    [property: JsonPropertyOrder(3)] string? Name);

internal sealed record CanonicalRest(
    [property: JsonPropertyOrder(0)] RestPolicy Policy,
    [property: JsonPropertyOrder(1)] int? Seconds,
    [property: JsonPropertyOrder(2)] int? MinimumSeconds,
    [property: JsonPropertyOrder(3)] int? MaximumSeconds);

internal sealed record CanonicalTimeConstraint(
    [property: JsonPropertyOrder(0)] TimeConstraintKind Kind,
    [property: JsonPropertyOrder(1)] long? DurationTicks);

internal sealed record CanonicalIntent(
    [property: JsonPropertyOrder(0)] WorkIntent WorkIntent,
    [property: JsonPropertyOrder(1)] IReadOnlyList<CanonicalMeasurement> Measurements);

internal sealed record CanonicalMeasurement(
    [property: JsonPropertyOrder(0)] MeasurementType Type,
    [property: JsonPropertyOrder(5)] MeasurementAggregation Aggregation,
    [property: JsonPropertyOrder(1)] IntensityLevel? Level,
    [property: JsonPropertyOrder(2)] string? Value,
    [property: JsonPropertyOrder(3)] CanonicalMeasurementRange? Range,
    [property: JsonPropertyOrder(4)] CanonicalPace? Pace);

internal sealed record CanonicalMeasurementRange(
    [property: JsonPropertyOrder(0)] string Min,
    [property: JsonPropertyOrder(1)] string Max);

internal sealed record CanonicalPace(
    [property: JsonPropertyOrder(0)] PaceUnit Unit,
    [property: JsonPropertyOrder(1)] long DurationTicks);

internal sealed record CanonicalScopedMeasurement(string Scope, int? MovementSequence, CanonicalMeasurement Target);
