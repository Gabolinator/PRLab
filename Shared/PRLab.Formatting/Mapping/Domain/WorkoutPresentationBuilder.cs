using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.Formatting.Mapping.Domain;

public sealed record WorkoutPresentationSource(Workout Workout,
    IReadOnlyDictionary<EquipmentId, string>? EquipmentNames = null,
    IReadOnlyDictionary<ExerciseId, string>? ExerciseNames = null,
    IReadOnlyDictionary<MovementId, string>? MovementNames = null);

public sealed record WorkoutStepPresentationSource(WorkoutBlockSegmentStepId Id, ExerciseId? ExerciseId,
    int Sequence, WorkoutStepKind StepKind, RestTarget? Rest, string? Notes, WorkoutStepPrescription? Prescription,
    Exercise? Exercise, WorkIntentPrescription? Intent);

public sealed class WorkoutPresentationBuilder : IPresentationBuilder<WorkoutPresentationSource, WorkoutPresentation>
{
    public WorkoutPresentation Build(WorkoutPresentationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var workout = source.Workout;
        return new(workout.Id, workout.Name, workout.Description?.GetContent(), workout.EstimatedDuration,
            workout.Blocks.OrderBy(assignment => assignment.Sequence).Select(assignment =>
                new WorkoutBlockAssignmentPresentation(assignment.Sequence, assignment.WorkoutBlockId,
                    assignment.WorkoutBlock is { } block ? new(block.Name, block.BlockType, block.BlockRepeatPrescription,
                        block.Segments.OrderBy(segment => segment.Sequence).Select(segment => BuildSegment(segment, source)).ToArray()) : null)).ToArray());
    }

    public WorkoutStepPresentation BuildStep(WorkoutStepPresentationSource step,
        IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null,
        IReadOnlyDictionary<ExerciseId, string>? exerciseNames = null,
        IReadOnlyDictionary<MovementId, string>? movementNames = null)
    {
        var prescription = step.Prescription;
        var exercise = step.Exercise;
        var diagnostics = new List<string>();
        var measurementResolutionFailed = false;
        IReadOnlyList<EffectiveMeasurementTarget> ResolveMeasurements(WorkRepeatPrescription? repeat = null)
        {
            try
            {
                return MeasurementTargetResolver.Resolve(step.Intent, exercise, prescription, repeat);
            }
            catch (ArgumentException exception)
            {
                measurementResolutionFailed = true;
                diagnostics.Add($"Measurement targets could not be resolved: {exception.Message}");
                return [];
            }
        }

        var measurements = ResolveMeasurements();
        var repeats = (prescription?.Partition?.RepeatDetails ?? []).ToDictionary(repeat => repeat.Sequence, repeat => ResolveMeasurements(repeat));
        if (step.StepKind == WorkoutStepKind.Exercise && exercise is null)
            diagnostics.Add(step.ExerciseId is null ? "Exercise is unspecified. Select an exercise." : "The selected exercise reference is unavailable. Select an available exercise.");
        if (step.StepKind == WorkoutStepKind.Instruction && string.IsNullOrWhiteSpace(step.Notes))
            diagnostics.Add("Instruction text is unavailable. Enter the instruction.");
        if (step.StepKind != WorkoutStepKind.Exercise && step.ExerciseId is not null)
            diagnostics.Add("An exercise reference is recorded on a non-exercise step. Review the step kind and reference.");

        return new(step.Id, step.ExerciseId, step.Sequence, step.StepKind, step.Rest, step.Notes, prescription,
            exercise is null ? null : BuildExercise(exercise, prescription, equipmentNames), measurements, repeats,
            ResolveLoadReferenceNames(exercise, prescription, exerciseNames, movementNames), diagnostics.Distinct().ToArray(),
            measurementResolutionFailed);
    }

    private WorkoutSegmentPresentation BuildSegment(WorkoutBlockSegment segment, WorkoutPresentationSource source) =>
        new(segment.Id, segment.Name, segment.Sequence, segment.WorkMode, segment.Intent, segment.ScoreType,
            segment.TimeConstraint, segment.IntervalPrescription, segment.EstimatedSegmentDuration, segment.RestAfterStep,
            segment.RestAfterSegment, segment.Steps.OrderBy(step => step.Sequence)
                .Select(step => BuildStep(new(step.Id, step.ExerciseId, step.Sequence, step.StepKind,
                    step.Rest, step.Notes, step.Prescription, step.Exercise, segment.Intent),
                    source.EquipmentNames, source.ExerciseNames, source.MovementNames)).ToArray());

    private static IReadOnlyDictionary<LoadReference, string> ResolveLoadReferenceNames(Exercise? exercise,
        WorkoutStepPrescription? prescription, IReadOnlyDictionary<ExerciseId, string>? exerciseNames,
        IReadOnlyDictionary<MovementId, string>? movementNames)
    {
        var references = (exercise?.Steps.Select(step => step.LoadTarget) ?? [])
            .Concat(prescription?.Partition?.RepeatDetails.Select(repeat => repeat.LoadTarget) ?? [])
            .Append(prescription?.LoadTarget)
            .Select(target => target?.LoadReference)
            .OfType<LoadReference>().Distinct();
        var names = new Dictionary<LoadReference, string>();
        foreach (var reference in references)
        {
            var name = reference.Name;
            if (string.IsNullOrWhiteSpace(name) && reference.ExerciseId is { } exerciseId)
                name = exercise?.Id == exerciseId ? exercise.Name : exerciseNames?.GetValueOrDefault(exerciseId);
            if (string.IsNullOrWhiteSpace(name) && reference.MovementId is { } movementId)
                name = exercise?.Steps.FirstOrDefault(step => step.MovementId == movementId)?.Movement?.Name
                    ?? movementNames?.GetValueOrDefault(movementId);
            if (!string.IsNullOrWhiteSpace(name)) names.Add(reference, name);
        }

        return names;
    }

    private static ExercisePresentation BuildExercise(Exercise exercise, WorkoutStepPrescription? prescription,
        IReadOnlyDictionary<EquipmentId, string>? equipmentNames)
    {
        var names = equipmentNames is null ? new Dictionary<EquipmentId, string>() : new Dictionary<EquipmentId, string>(equipmentNames);
        foreach (var requirement in exercise.Steps.SelectMany(step => step.Movement?.EquipmentRequirements ?? []))
        {
            if (!string.IsNullOrWhiteSpace(requirement.Equipment?.Name))
            {
                names[requirement.EquipmentId] = requirement.Equipment.Name;
            }
        }

        var equipment = Resolve(() => ExerciseEquipmentResolver.Resolve(exercise, prescription?.EquipmentConfigurationOverrides));
        var assistance = Resolve(() => ExerciseAssistanceResolver.Resolve(exercise, prescription?.AssistanceOverrides, prescription?.EquipmentConfigurationOverrides));
        var execution = Resolve(() => ResolveExecution(exercise, prescription));
        return new(exercise.Id, exercise.Name, exercise.Description?.GetContent(),
            exercise.Steps.OrderBy(step => step.Sequence).Select(step => BuildMovement(exercise, step, prescription)).ToArray(),
            names, equipment, assistance, execution);
    }

    private static ExerciseMovementPresentation BuildMovement(Exercise exercise, ExerciseSteps step, WorkoutStepPrescription? prescription)
    {
        LateralityExecution? side = null;
        var failed = false;
        try
        {
            side = ExerciseLateralityResolver.Resolve(exercise, step, prescription);
        }
        catch (ArgumentException)
        {
            failed = true;
        }

        var movement = step.Movement;
        return new(step.Id, step.MovementId, step.Sequence, movement is null ? null :
            new(movement.Name, movement.Technique, movement.ExecutionPositions.ToDictionary(position => position.Id, position => position.Name)),
            step.Target, step.LoadTarget, step.RestBetweenReps, step.TransitionAfterStep, side, failed,
            step.SideExecution, step.SideExecutionSpecified, step.MeasurementTargets.ToArray(), step.MeasurementTargetsSpecified,
            step.EquipmentConfigurations.ToArray(), step.EquipmentConfigurationsSpecified, step.AssistanceConfigurations.ToArray(),
            step.AssistanceConfigurationsSpecified, step.ExecutionDetails);
    }

    private static IReadOnlyDictionary<ExerciseStepsId, RepExecutionDetails> ResolveExecution(Exercise exercise, WorkoutStepPrescription? prescription)
    {
        var overrides = prescription?.ExecutionOverrides ?? [];
        ExerciseExecutionResolver.Validate(exercise, overrides);
        var byStep = overrides.ToDictionary(item => item.ExerciseStepId);
        return exercise.Steps.ToDictionary(component => component.Id,
            component => ExerciseExecutionResolver.Resolve(component, byStep.GetValueOrDefault(component.Id)));
    }

    private static T? Resolve<T>(Func<T> resolve) where T : class
    {
        try
        {
            return resolve();
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
