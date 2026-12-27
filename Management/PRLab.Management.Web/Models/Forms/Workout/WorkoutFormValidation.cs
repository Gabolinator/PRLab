using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Models.Forms.Workout;

internal static class WorkoutFormValidation
{
    public static bool IsValidDuration(EstimatedDuration? duration) => duration is null ||
        (duration.Expected is not null || duration.Minimum is not null || duration.Maximum is not null)
        && duration.Expected is not { Ticks: < 0 } && duration.Minimum is not { Ticks: < 0 }
        && duration.Maximum is not { Ticks: < 0 }
        && !(duration.Minimum > duration.Maximum)
        && !(duration.Expected < duration.Minimum) && !(duration.Expected > duration.Maximum);

    public static IReadOnlyList<LateralityExecution> AllowedSides(WorkTargetScope? scope) => scope switch
    {
        WorkTargetScope.Total => [LateralityExecution.NotApplicable, LateralityExecution.Alternating],
        WorkTargetScope.PerSide => [LateralityExecution.Alternating, LateralityExecution.LeftThenRight,
            LateralityExecution.RightThenLeft, LateralityExecution.WeakSideFirst],
        WorkTargetScope.Left => [LateralityExecution.LeftOnly],
        WorkTargetScope.Right => [LateralityExecution.RightOnly],
        _ => [LateralityExecution.NotApplicable]
    };

    public static IEnumerable<string> ValidateBlocks(IReadOnlyList<WorkoutBlockAssignmentPutDTO> blocks)
    {
        for (var blockIndex = 0; blockIndex < blocks.Count; blockIndex++)
        {
            var assignment = blocks[blockIndex];
            var location = $"Block {blockIndex + 1}";
            if (assignment.Block is not { } block)
            {
                if (assignment.WorkoutBlockId.GetValueOrDefault() == Guid.Empty)
                    yield return $"{location}: select an existing block.";
                continue;
            }

            if (!ValidName(block.Name)) yield return $"{location}: enter a block name between 2 and 200 characters.";
            if (block.RepeatPrescription.RepeatCount < 1 || !IsValidDuration(block.RepeatPrescription.EstimatedRepeatDuration)
                || !ValidRest(block.RepeatPrescription.RestAfterBlock) || !ValidRest(block.RepeatPrescription.RestBetweenRepeats))
                yield return $"{location}: enter valid repeat, rest and duration values.";

            var segmentIndex = 0;
            foreach (var segment in block.Segments ?? [])
            {
                segmentIndex++;
                foreach (var error in ValidateSegment(segment, $"{location}, segment {segmentIndex}"))
                    yield return error;
            }
        }
    }

    private static bool ValidName(string? name) => name?.Trim().Length is >= 2 and <= 200 &&
        StringNormalization.NormalizeNameKey(name!).Length is > 0 and <= 200;

    private static IEnumerable<string> ValidateSegment(WorkoutBlockSegmentPutDTO segment, string location)
    {
        if (!ValidName(segment.Name)) yield return $"{location}: enter a segment name between 2 and 200 characters.";
        if ((segment.WorkMode == WorkMode.Intervals && segment.IntervalPrescription?.Duration is not { Ticks: > 0 }) ||
            !IsValidDuration(segment.EstimatedSegmentDuration) || !ValidConstraint(segment.TimeConstraint) ||
            !ValidRest(segment.RestAfterStep) || !ValidRest(segment.RestAfterSegment) || !ValidMeasurementTargets(segment.Intent.MeasurementTargets))
            yield return $"{location}: check interval, rest, intensity and duration values.";

        var stepIndex = 0;
        foreach (var step in segment.Steps ?? [])
        {
            var stepLocation = $"{location}, step {++stepIndex}";
            if (step.Notes?.Length > 1000) yield return $"{stepLocation}: notes can contain up to 1000 characters.";
            switch (step.StepKind)
            {
                case WorkoutStepKind.Exercise:
                    if (step.ExerciseId.GetValueOrDefault() == Guid.Empty)
                        yield return $"{stepLocation}: select an exercise.";
                    if (step.Prescription is not { } prescription)
                    {
                        yield return $"{stepLocation}: configure the exercise prescription.";
                    }
                    else
                    {
                        foreach (var error in ValidatePrescription(prescription))
                            yield return $"{stepLocation}: {error}";
                    }
                    break;
                case WorkoutStepKind.Instruction when string.IsNullOrWhiteSpace(step.Notes):
                    yield return $"{stepLocation}: enter instructions.";
                    break;
                case WorkoutStepKind.Rest when step.Rest is null || step.Rest.Policy == RestPolicy.None || !ValidRest(step.Rest):
                    yield return $"{stepLocation}: enter a valid rest target.";
                    break;
            }
        }
    }

    private static IEnumerable<string> ValidatePrescription(WorkoutStepPrescriptionPutDTO prescription)
    {
        if (!ValidTarget(prescription.WorkTarget) || !ValidLoad(prescription.LoadTarget) ||
            !ValidRest(prescription.RestAfterStep) || !ValidConstraint(prescription.TimeConstraint) ||
            !IsValidDuration(prescription.EstimatedStepDuration) || !ValidMeasurementTargets(prescription.IntentOverride?.MeasurementTargets))
            yield return "Check work and load targets, rest, intensity and duration values.";

        if (!ValidMeasurementOverrides(prescription.MeasurementOverrides))
            yield return "Measurement overrides must define valid targets or suppressions with unique measurement types, aggregations and scopes.";

        if (prescription.SideExecution is { } side && !AllowedSides(prescription.WorkTarget?.Scope).Contains(side))
            yield return "Side execution must match the work target scope.";

        if (prescription.Partition is { } partition && !ValidPartition(partition))
            yield return "Check the partition repeat count, rest and repeat details.";

        var equipment = prescription.EquipmentConfigurationOverrides ?? [];
        if (equipment.Any(item => item.Configuration.EquipmentId == Guid.Empty ||
                                  item.Configuration.Quantity is <= 0 ||
                                  item.Configuration.Measurement is { } measurement &&
                                  (!double.IsFinite(measurement.Value) || measurement.Value <= 0)) ||
            equipment.DistinctBy(item => (item.ExerciseStepId, item.Configuration.EquipmentId)).Count() != equipment.Count)
            yield return "Select valid equipment and avoid duplicate equipment overrides in the same scope.";

        var executions = prescription.ExecutionOverrides ?? [];
        if (executions.Any(item => item.ExerciseStepId == Guid.Empty || !ValidExecution(item.ExecutionDetails)) ||
            executions.DistinctBy(item => item.ExerciseStepId).Count() != executions.Count)
            yield return "Supply valid execution instructions for each distinct exercise step.";

        var assistance = prescription.AssistanceOverrides ?? [];
        if (assistance.Any(item => item.ExerciseStepId == Guid.Empty ||
            (item.Configurations ?? []).Any(configuration =>
                configuration.Mechanism == AssistanceMechanism.Equipment && configuration.EquipmentId.GetValueOrDefault() == Guid.Empty ||
                configuration.Instructions?.Length > 1000)) ||
            assistance.DistinctBy(item => item.ExerciseStepId).Count() != assistance.Count)
            yield return "Select distinct exercise steps and enter valid assistance configurations.";
    }

    private static bool ValidExecution(RepExecutionDetails details)
    {
        var positions = details.PositionExecutions ?? [];
        return (details.Eccentric is not null || details.Concentric is not null || positions.Count > 0 || !string.IsNullOrWhiteSpace(details.Intent))
            && details.Intent?.Length is not > 500
            && ValidPhase(details.Eccentric) && ValidPhase(details.Concentric)
            && positions.All(position => position.PositionId != Guid.Empty && position.DurationSeconds is not <= 0)
            && positions.DistinctBy(position => position.PositionId).Count() == positions.Count;
    }

    private static bool ValidPhase(RepPhaseExecutionDetails? phase) => phase is null ||
        (phase.Intent is not null || phase.DurationSeconds is not null) && phase.DurationSeconds is not < 0;

    private static bool ValidPartition(WorkPartitionPrescription partition)
    {
        var repeats = partition.RepeatDetails ?? [];
        return ValidRest(partition.RestBetweenRepeats) && (partition.Strategy switch
        {
            WorkPartitionStrategy.Repeated => partition.RepeatCount is >= 1 &&
                (partition.RepeatCount != 1 || partition.RestBetweenRepeats is null),
            WorkPartitionStrategy.VariableRepeats => repeats.Count > 0 && repeats.All(ValidRepeat),
            _ => true
        });
    }

    private static bool ValidRepeat(WorkRepeatPrescription repeat) =>
        (repeat.WorkTarget is not null || repeat.LoadTarget is not null || repeat.MeasurementOverrides is { Count: > 0 } ||
            repeat.RestAfterRepeat is not null || !string.IsNullOrWhiteSpace(repeat.Notes))
        && ValidTarget(repeat.WorkTarget) && ValidLoad(repeat.LoadTarget) &&
            ValidMeasurementOverrides(repeat.MeasurementOverrides) && ValidRest(repeat.RestAfterRepeat);

    private static bool ValidTarget(WorkTarget? target) => target is null ||
        double.IsFinite(target.Value) && target.Value > 0 && target.TargetType != WorkTargetType.Unspecified;

    private static bool ValidConstraint(TimeConstraint? constraint) => constraint is null ||
        constraint.Kind == TimeConstraintKind.RemainingSegmentTime || constraint.Duration is { Ticks: > 0 };

    private static bool ValidRest(RestTarget? rest) => rest is null || new ExerciseRestFormModel
    {
        Policy = rest.Policy, Seconds = rest.Seconds, MinimumSeconds = rest.MinimumSeconds, MaximumSeconds = rest.MaximumSeconds
    }.IsValid;

    private static bool ValidLoad(LoadTarget? load) => load is null || !new ExerciseLoadFormModel
    {
        Type = load.Type, Value = load.Value, Unit = load.Unit, ReferenceRepMax = load.ReferenceRepMax,
        ReferenceKind = load.LoadReference?.Kind, ReferenceId = load.LoadReference?.ExerciseId ?? load.LoadReference?.MovementId,
        ReferenceName = load.LoadReference?.Name
    }.Validate().Any();

    public static bool ValidMeasurementTargets(ICollection<MeasurementTarget>? targets) => targets is null ||
        targets.All(ValidMeasurement) && targets.DistinctBy(target => (target.Type, target.Aggregation)).Count() == targets.Count;

    private static bool ValidMeasurementOverrides(ICollection<MeasurementOverride>? overrides) => overrides is null ||
        overrides.All(item => Enum.IsDefined(item.Type) && Enum.IsDefined(item.Aggregation) && item.ExerciseStepId != Guid.Empty &&
            (item.Target is null || item.Type == item.Target.Type && item.Aggregation == item.Target.Aggregation && ValidMeasurement(item.Target))) &&
        overrides.DistinctBy(item => (item.ExerciseStepId, item.Type, item.Aggregation)).Count() == overrides.Count;

    private static bool ValidMeasurement(MeasurementTarget target)
    {
        if (!Enum.IsDefined(target.Type) || !Enum.IsDefined(target.Aggregation)) return false;
        var count = (target.Value.HasValue ? 1 : 0) + (target.Range is null ? 0 : 1) +
            (target.PaceTarget is null ? 0 : 1) + (target.Level.HasValue ? 1 : 0);
        if (count != 1) return false;
        return target.Type switch
        {
            MeasurementType.Pace => target.PaceTarget is { Duration.Ticks: > 0 } pace && Enum.IsDefined(pace.Unit),
            MeasurementType.Qualitative => target.Level is { } level && Enum.IsDefined(level),
            _ when target.Range is { } range => range.MinValue <= range.MaxValue &&
                ValidMeasurementValue(target.Type, range.MinValue) && ValidMeasurementValue(target.Type, range.MaxValue),
            _ => target.Value is { } value && ValidMeasurementValue(target.Type, value)
        };
    }

    private static bool ValidMeasurementValue(MeasurementType type, double value) => double.IsFinite(value) && (type switch
    {
        MeasurementType.Rpe => value is >= 0 and <= 10,
        MeasurementType.PercentMaxHeartRate => value is >= 0 and <= 100,
        MeasurementType.Zone => value is >= 1 and <= 5,
        _ => value > 0
    });
}
