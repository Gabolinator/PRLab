using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;

namespace PRLab.Application.WorkoutFingerprinting.Canonical.V1;

internal sealed record CanonicalWorkout(
    [property: JsonPropertyOrder(0)] string Convention,
    [property: JsonPropertyOrder(1)] IReadOnlyList<CanonicalBlock> Blocks);

internal sealed record CanonicalStandaloneBlock(
    [property: JsonPropertyOrder(0)] string Convention,
    [property: JsonPropertyOrder(1)] CanonicalBlock Block);

internal sealed record CanonicalBlock(
    [property: JsonPropertyOrder(0)] WorkoutBlockType BlockType,
    [property: JsonPropertyOrder(1)] int RepeatCount,
    [property: JsonPropertyOrder(2)] long? PrepareTicks,
    [property: JsonPropertyOrder(3)] CanonicalRest? RestBetweenRepeats,
    [property: JsonPropertyOrder(4)] CanonicalRest? RestAfterBlock,
    [property: JsonPropertyOrder(5)] IReadOnlyList<CanonicalSegment> Segments);

internal sealed record CanonicalSegment(
    [property: JsonPropertyOrder(0)] WorkMode WorkMode,
    [property: JsonPropertyOrder(1)] CanonicalIntent? Intent,
    [property: JsonPropertyOrder(2)] WorkoutScoreType ScoreType,
    [property: JsonPropertyOrder(3)] CanonicalTimeConstraint? TimeConstraint,
    [property: JsonPropertyOrder(4)] CanonicalInterval? Interval,
    [property: JsonPropertyOrder(5)] CanonicalRest? RestAfterStep,
    [property: JsonPropertyOrder(6)] CanonicalRest? RestAfterSegment,
    [property: JsonPropertyOrder(7)] IReadOnlyList<CanonicalStep> Steps);

internal sealed record CanonicalInterval(
    [property: JsonPropertyOrder(0)] long DurationTicks,
    [property: JsonPropertyOrder(1)] IntervalScope Scope,
    [property: JsonPropertyOrder(2)] bool StartsOnClock);

internal sealed record CanonicalStep(
    [property: JsonPropertyOrder(0)] WorkoutStepKind StepKind,
    [property: JsonPropertyOrder(1)] Guid? ExerciseId,
    [property: JsonPropertyOrder(2)] CanonicalWork? Work,
    [property: JsonPropertyOrder(3)] CanonicalLoad? Load,
    [property: JsonPropertyOrder(4)] CanonicalRest? Rest,
    [property: JsonPropertyOrder(5)] CanonicalRest? RestAfterStep,
    [property: JsonPropertyOrder(6)] CanonicalTimeConstraint? TimeConstraint,
    [property: JsonPropertyOrder(7)] CanonicalIntent? Intent,
    [property: JsonPropertyOrder(8)] CanonicalPartition? Partition,
    [property: JsonPropertyOrder(9)] LateralityExecution? SideExecution,
    [property: JsonPropertyOrder(10)] IReadOnlyList<string> Notes,
    [property: JsonPropertyOrder(11)] CanonicalExercise? Exercise,
    [property: JsonPropertyOrder(12), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<CanonicalMeasurement>? Measurements = null);
