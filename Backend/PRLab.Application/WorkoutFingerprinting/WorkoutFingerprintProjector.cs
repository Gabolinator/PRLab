using System.Globalization;
using PRLab.Application.WorkoutFingerprinting.Canonical.V1;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;

namespace PRLab.Application.WorkoutFingerprinting;

internal static class WorkoutFingerprintProjector
{
    internal static CanonicalWorkout Project(Workout workout, string convention) =>
        new(convention, workout.Blocks.Select(ProjectAssignedBlock).ToArray());

    internal static CanonicalBlock ProjectBlock(WorkoutBlock block)
    {
        var repeat = block.BlockRepeatPrescription;
        return new CanonicalBlock(
            block.BlockType,
            repeat.RepeatCount,
            repeat.PrepareTime?.Ticks,
            ProjectRest(repeat.RestBetweenRepeats),
            ProjectRest(repeat.RestAfterBlock),
            block.Segments.Select(ProjectSegment).ToArray());
    }

    internal static IReadOnlyList<CanonicalEquipment> ProjectEquipment(IEnumerable<EquipmentConfiguration> configurations) =>
        configurations
            .OrderBy(item => item.EquipmentId.Value)
            .ThenBy(item => item.Quantity)
            .ThenBy(item => item.Usage)
            .ThenBy(item => item.Measurement?.Type)
            .ThenBy(item => item.Measurement?.Unit)
            .ThenBy(item => item.Measurement?.Value)
            .Select(item => new CanonicalEquipment(
                item.EquipmentId.Value,
                item.Quantity,
                item.Usage,
                item.Measurement is { } measurement
                    ? new CanonicalEquipmentMeasurement(measurement.Type, measurement.Unit, Number(measurement.Value))
                    : null))
            .ToArray();

    private static CanonicalBlock ProjectAssignedBlock(WorkoutBlockAssignment assignment)
    {
        var block = assignment.WorkoutBlock;
        if (block is null || block.Id != assignment.WorkoutBlockId)
        {
            throw new InvalidOperationException($"Block '{assignment.WorkoutBlockId}' must be loaded to fingerprint a workout.");
        }

        return ProjectBlock(block);
    }

    private static CanonicalSegment ProjectSegment(WorkoutBlockSegment segment) =>
        new(
            segment.WorkMode,
            ProjectIntent(segment.Intent),
            segment.ScoreType,
            ProjectTimeConstraint(segment.TimeConstraint),
            segment.IntervalPrescription is { } interval
                ? new CanonicalInterval(interval.Duration.Ticks, interval.Scope, interval.StartsOnClock)
                : null,
            ProjectRest(segment.RestAfterStep),
            ProjectRest(segment.RestAfterSegment),
            segment.Steps.Select(ProjectStep).ToArray());

    private static CanonicalStep ProjectStep(WorkoutBlockSegmentStep step)
    {
        var prescription = step.Prescription;
        var notes = new[] { NormalizeText(step.Notes), NormalizeText(prescription?.Notes) }
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new CanonicalStep(
            step.StepKind,
            step.ExerciseId?.Value,
            ProjectWork(prescription?.WorkTarget),
            ProjectLoad(prescription?.LoadTarget),
            ProjectRest(step.Rest),
            ProjectRest(prescription?.RestAfterStep),
            ProjectTimeConstraint(prescription?.TimeConstraint),
            ProjectIntent(prescription?.IntentOverride),
            ProjectPartition(prescription?.Partition, step.Exercise, prescription),
            step.Exercise is { Steps.Count: 1 } exercise
                ? ExerciseLateralityResolver.Resolve(exercise, exercise.Steps.Single(), prescription)
                : prescription?.SideExecution,
            notes,
            ProjectExercise(step, prescription),
            ProjectMeasurements(MeasurementTargetResolver.Resolve(null, step.Exercise, prescription).Where(item => item.Scope == MeasurementTargetScope.Exercise).Select(item => item.Target)));
    }

    private static CanonicalExercise? ProjectExercise(WorkoutBlockSegmentStep step, WorkoutStepPrescription? prescription)
    {
        if (step.ExerciseId is null && step.StepKind != WorkoutStepKind.Exercise)
        {
            return null;
        }

        if (step.Exercise is not { } exercise || exercise.Id != step.ExerciseId)
        {
            throw new InvalidOperationException($"Exercise '{step.ExerciseId}' must be loaded to fingerprint a workout.");
        }

        var components = exercise.Steps.OrderBy(component => component.Sequence).ToArray();
        foreach (var component in components)
        {
            if (component.Movement is not { } movement || movement.Id != component.MovementId)
            {
                throw new InvalidOperationException($"Movement '{component.MovementId}' must be loaded to fingerprint a workout.");
            }
        }

        var equipment = ExerciseEquipmentResolver.Resolve(exercise, prescription?.EquipmentConfigurationOverrides);
        var assistance = ExerciseAssistanceResolver.Resolve(
            exercise, prescription?.AssistanceOverrides, prescription?.EquipmentConfigurationOverrides);
        var executionOverrides = prescription?.ExecutionOverrides ?? [];
        ExerciseExecutionResolver.Validate(exercise, executionOverrides);
        var executionByStep = executionOverrides.ToDictionary(item => item.ExerciseStepId);
        var equipmentByStep = equipment.Steps.ToDictionary(item => item.ExerciseStepId);

        var projectedComponents = components
            .Select(component => ProjectComponent(
                component,
                equipmentByStep[component.Id],
                assistance[component.Id],
                executionByStep.GetValueOrDefault(component.Id),
                components.Length == 1 ? null : component.SideExecution,
                MeasurementTargetResolver.Resolve(null, exercise, prescription).Where(item => item.ExerciseStepId == component.Id).Select(item => item.Target).ToArray()))
            .ToArray();

        return new CanonicalExercise(ProjectEquipment(equipment.ExerciseWide), projectedComponents);
    }

    private static CanonicalComponent ProjectComponent(
        ExerciseSteps component,
        EffectiveExerciseStepEquipment equipment,
        IReadOnlyList<AssistanceConfiguration> assistance,
        RepExecutionOverride? executionOverride,
        LateralityExecution? sideExecution,
        IReadOnlyList<MeasurementTarget> measurements)
    {
        var execution = ExerciseExecutionResolver.Resolve(component, executionOverride);
        var alternatives = equipment.UnresolvedRequiredGroups
            .Select(group => group.Select(id => id.Value).Order().ToArray())
            .OrderBy(group => string.Join(",", group), StringComparer.Ordinal)
            .ToArray();
        var projectedAssistance = assistance
            .Select(item => new CanonicalAssistance(item.Mechanism, item.Effect, item.EquipmentId?.Value, NormalizeText(item.Instructions)))
            .OrderBy(item => item.Mechanism)
            .ThenBy(item => item.EquipmentId)
            .ThenBy(item => item.Effect)
            .ThenBy(item => item.Instructions, StringComparer.Ordinal)
            .ToArray();
        var positions = execution.PositionExecutions
            .OrderBy(position => position.PositionId.Value)
            .Select(position => new CanonicalPositionExecution(position.PositionId.Value, position.Intent, position.DurationSeconds))
            .ToArray();

        return new CanonicalComponent(
            component.MovementId.Value,
            component.Movement.Technique,
            component.Movement.Laterality,
            ProjectWork(component.Target),
            ProjectLoad(component.LoadTarget),
            ProjectRest(component.RestBetweenReps),
            ProjectRest(component.TransitionAfterStep),
            ProjectEquipment(equipment.Configurations),
            alternatives,
            new CanonicalExecution(
                ProjectPhase(execution.Eccentric),
                ProjectPhase(execution.Concentric),
                positions,
                NormalizeText(execution.Intent)),
            projectedAssistance,
            sideExecution,
            ProjectMeasurements(measurements));
    }

    private static IReadOnlyList<CanonicalMeasurement> ProjectMeasurements(IEnumerable<MeasurementTarget> targets) =>
        targets.OrderBy(target => target.Type).ThenBy(target => target.Aggregation).Select(ProjectMeasurement).ToArray();

    private static CanonicalPartition? ProjectPartition(WorkPartitionPrescription? partition, Exercise? exercise, WorkoutStepPrescription? prescription) =>
        partition is null ? null : new CanonicalPartition(
            partition.Strategy,
            partition.RepeatCount,
            ProjectRest(partition.RestBetweenRepeats),
            partition.RepeatDetails
                .OrderBy(repeat => repeat.Sequence)
                .Select(repeat => new CanonicalRepeat(
                    ProjectWork(repeat.WorkTarget),
                    ProjectLoad(repeat.LoadTarget),
                    MeasurementTargetResolver.Resolve(null, exercise, prescription, repeat)
                        .Select(item => new CanonicalScopedMeasurement(item.Scope.ToString(), exercise?.Steps.SingleOrDefault(component => component.Id == item.ExerciseStepId)?.Sequence, ProjectMeasurement(item.Target)))
                        .OrderBy(item => item.Scope).ThenBy(item => item.MovementSequence).ThenBy(item => item.Target.Type).ThenBy(item => item.Target.Aggregation).ToArray(),
                    ProjectRest(repeat.RestAfterRepeat),
                    NormalizeText(repeat.Notes)))
                .ToArray());

    private static CanonicalWork? ProjectWork(WorkTarget? work) =>
        work is null ? null : new CanonicalWork(work.TargetType, work.Scope, Number(work.Value));

    private static CanonicalLoad? ProjectLoad(LoadTarget? load) =>
        load is null ? null : new CanonicalLoad(
            load.Type,
            load.Unit,
            load.Value is { } value ? Number(value) : null,
            load.ReferenceRepMax,
            load.LoadReference is { } reference
                ? new CanonicalLoadReference(reference.Kind, reference.ExerciseId?.Value, reference.MovementId?.Value, NormalizeText(reference.Name))
                : null);

    private static CanonicalRest? ProjectRest(RestTarget? rest) =>
        rest is null ? null : new CanonicalRest(rest.Policy, rest.Seconds, rest.MinimumSeconds, rest.MaximumSeconds);

    private static CanonicalTimeConstraint? ProjectTimeConstraint(TimeConstraint? time) =>
        time is null ? null : new CanonicalTimeConstraint(time.Kind, time.Duration?.Ticks);

    private static CanonicalPhase? ProjectPhase(RepPhaseExecutionDetails? phase) =>
        phase is null ? null : new CanonicalPhase(phase.Intent, phase.DurationSeconds);

    private static CanonicalIntent? ProjectIntent(WorkIntentPrescription? intent) =>
        intent is null ? null : new CanonicalIntent(intent.WorkIntent, ProjectMeasurements(intent.MeasurementTargets));

    private static CanonicalMeasurement ProjectMeasurement(MeasurementTarget intensity) =>
        new CanonicalMeasurement(
            intensity.Type,
            intensity.Aggregation,
            intensity.Level,
            intensity.Value is { } value ? Number(value) : null,
            intensity.Range is { } range ? new CanonicalMeasurementRange(Number(range.MinValue), Number(range.MaxValue)) : null,
            intensity.PaceTarget is { } pace ? new CanonicalPace(pace.Unit, pace.Duration.Ticks) : null);

    private static string Number(decimal value) => value.ToString("G29", CultureInfo.InvariantCulture);

    private static string? NormalizeText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ReplaceLineEndings("\n").Normalize();
}
