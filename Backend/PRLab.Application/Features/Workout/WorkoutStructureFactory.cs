using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Utilities;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;

namespace PRLab.Application.Features.Workout;

public static class WorkoutStructureFactory
{
    public static WorkoutBlock BuildBlock(WorkoutBlockInput input, User user,
        Func<ExerciseId, ExerciseEntity?>? resolveExercise = null, WorkoutBlock? existing = null, bool clone = false)
    {
        ValidateName(input.Name, "Block");
        if (!Enum.IsDefined(input.BlockType) || input.RepeatPrescription is null)
            throw new ArgumentException("A valid block type and repeat prescription are required.");

        var repeat = input.RepeatPrescription with
        {
            RestBetweenRepeats = input.RepeatPrescription.RestBetweenRepeats is { } between ? between with { } : null,
            RestAfterBlock = input.RepeatPrescription.RestAfterBlock is { } after ? after with { } : null,
            EstimatedRepeatDuration = input.RepeatPrescription.EstimatedRepeatDuration is { } duration ? duration with { } : null
        };
        var block = WorkoutBlock.NewUserCreated(input.Name, input.BlockType, user, repeat, input.Visibility ?? existing?.Visibility.Scope);
        if (existing is not null && !clone)
        {
            block = block with { Id = existing.Id };
        }

        var segments = input.Segments ?? existing?.Segments.Select(ToInput).ToArray() ?? [];
        ValidateSequences(segments.Select(segment => segment.Sequence), "segment");
        var existingSegments = existing?.Segments.ToDictionary(segment => segment.Id) ?? [];
        ValidateIds(segments.Select(segment => segment.Id), existingSegments.Keys, "segment");
        foreach (var segmentInput in segments.OrderBy(segment => segment.Sequence))
        {
            var original = segmentInput.Id is { } id ? existingSegments[id] : null;
            var segment = BuildSegment(segmentInput, block.Id, original, clone, resolveExercise);
            block.AddSegment(segment, user, segmentInput.Sequence);
        }

        return block;
    }

    public static bool SameContent(WorkoutBlock left, WorkoutBlock right) =>
        left.Name == right.Name && left.BlockType == right.BlockType &&
        left.BlockRepeatPrescription == right.BlockRepeatPrescription && left.Visibility.Scope == right.Visibility.Scope &&
        left.Segments.Count == right.Segments.Count && left.Segments.Zip(right.Segments).All(pair => SameSegment(pair.First, pair.Second));

    public static void ValidateName(string? name, string entity)
    {
        if (string.IsNullOrWhiteSpace(name) || FormatingUtilities.NormalizeName(name).Length > 200 ||
            FormatingUtilities.NormalizeNameKey(name).Length is 0 or > 200)
        {
            throw new ArgumentException($"{entity} name must contain a valid normalized value of at most 200 characters.");
        }
    }

    private static WorkoutBlockSegment BuildSegment(WorkoutSegmentInput input, WorkoutBlockId blockId,
        WorkoutBlockSegment? existing, bool clone, Func<ExerciseId, ExerciseEntity?>? resolveExercise)
    {
        ValidateName(input.Name, "Segment");
        if (!Enum.IsDefined(input.WorkMode) || !Enum.IsDefined(input.ScoreType) || input.Intent is null)
            throw new ArgumentException("A valid segment work mode, score type and intent are required.");

        var segment = WorkoutBlockSegment.NewWithId(
            existing is not null && !clone ? existing.Id : WorkoutBlockSegmentId.New(),
            blockId, input.Name, input.Sequence, input.WorkMode, CopyIntent(input.Intent)!, input.ScoreType,
            input.TimeConstraint is { } time ? time with { } : null,
            input.IntervalPrescription is { } interval ? new(interval.Duration, interval.Scope, interval.StartsOnClock) : null,
            input.EstimatedSegmentDuration is { } duration ? duration with { } : null,
            input.RestAfterStep is { } stepRest ? stepRest with { } : null,
            input.RestAfterSegment is { } segmentRest ? segmentRest with { } : null);

        var steps = input.Steps ?? existing?.Steps.Select(ToInput).ToArray() ?? [];
        ValidateSequences(steps.Select(step => step.Sequence), "step");
        ValidateIds(steps.Select(step => step.Id), existing?.Steps.Select(step => step.Id) ?? [], "step");
        var existingSteps = existing?.Steps.ToDictionary(step => step.Id) ?? [];
        foreach (var stepInput in steps.OrderBy(step => step.Sequence))
        {
            var original = stepInput.Id is { } originalId ? existingSteps[originalId] : null;
            var step = BuildStep(stepInput, segment.Id, resolveExercise, original);
            if (!clone && stepInput.Id is { } id)
            {
                step = step with { Id = id };
            }

            segment.AddStep(step);
        }

        return segment;
    }

    private static WorkoutBlockSegmentStep BuildStep(WorkoutStepInput input, WorkoutBlockSegmentId segmentId, Func<ExerciseId, ExerciseEntity?>? resolveExercise, WorkoutBlockSegmentStep? existing)
    {
        if (input.Notes?.Length > 1000 || input.Sequence < 1)
            throw new ArgumentException("Step sequence must be positive and notes must contain at most 1000 characters.");

        switch (input.StepKind)
        {
            case WorkoutStepKind.Exercise when input.ExerciseId is { } id && id.Value != Guid.Empty &&
                input.Prescription is not null && input.Rest is null:
                var prescription = CopyPrescription(input.Prescription,
                    input.PreserveEquipmentOverrides ? existing?.Prescription?.EquipmentConfigurationOverrides : null,
                    input.PreserveExecutionOverrides ? existing?.Prescription?.ExecutionOverrides : null,
                    input.PreserveAssistanceOverrides ? existing?.Prescription?.AssistanceOverrides : null);
                if (resolveExercise is null)
                    return WorkoutBlockSegmentStep.NewExerciseStep(segmentId, id, input.Sequence, prescription, input.Notes);
                var exercise = resolveExercise(id) ?? throw new ArgumentException($"Exercise '{id.Value}' was not found.");
                return WorkoutBlockSegmentStep.NewExerciseStep(segmentId, exercise, input.Sequence, prescription, input.Notes)
                    with { Notes = input.Notes };
            case WorkoutStepKind.Rest when input.Rest is not null && input.ExerciseId is null && input.Prescription is null:
                return WorkoutBlockSegmentStep.NewRestStep(segmentId, input.Rest with { }, input.Sequence, input.Notes);
            case WorkoutStepKind.Instruction when !string.IsNullOrWhiteSpace(input.Notes) &&
                input.ExerciseId is null && input.Prescription is null && input.Rest is null:
                return WorkoutBlockSegmentStep.NewInstructionStep(segmentId, input.Notes, input.Sequence);
            default:
                throw new ArgumentException("Exercise steps require an exercise and prescription, rest steps require rest, and instruction steps require notes. Only fields applicable to the step kind may be specified.");
        }
    }

    private static WorkoutSegmentInput ToInput(WorkoutBlockSegment segment) => new()
    {
        Id = segment.Id, Name = segment.Name, Sequence = segment.Sequence,
        WorkMode = segment.WorkMode, Intent = segment.Intent, ScoreType = segment.ScoreType,
        TimeConstraint = segment.TimeConstraint, IntervalPrescription = segment.IntervalPrescription,
        EstimatedSegmentDuration = segment.EstimatedSegmentDuration, RestAfterStep = segment.RestAfterStep,
        RestAfterSegment = segment.RestAfterSegment, Steps = segment.Steps.Select(ToInput).ToArray()
    };

    private static WorkoutStepInput ToInput(WorkoutBlockSegmentStep step) => new()
    {
        Id = step.Id, StepKind = step.StepKind, Sequence = step.Sequence, ExerciseId = step.ExerciseId,
        Prescription = step.Prescription, Rest = step.Rest, Notes = step.Notes
    };

    private static bool SameSegment(WorkoutBlockSegment left, WorkoutBlockSegment right) =>
        left.Id == right.Id && left.Sequence == right.Sequence && left.Name == right.Name &&
        left.WorkMode == right.WorkMode && left.Intent == right.Intent && left.ScoreType == right.ScoreType &&
        left.TimeConstraint == right.TimeConstraint && left.IntervalPrescription == right.IntervalPrescription &&
        left.EstimatedSegmentDuration == right.EstimatedSegmentDuration && left.RestAfterStep == right.RestAfterStep &&
        left.RestAfterSegment == right.RestAfterSegment && left.Steps.Count == right.Steps.Count &&
        left.Steps.Zip(right.Steps).All(pair => SameStep(pair.First, pair.Second));

    private static bool SameStep(WorkoutBlockSegmentStep left, WorkoutBlockSegmentStep right) =>
        left.Id == right.Id && left.Sequence == right.Sequence && left.StepKind == right.StepKind &&
        left.ExerciseId == right.ExerciseId && left.Rest == right.Rest && left.Notes == right.Notes &&
        SamePrescription(left.Prescription, right.Prescription);

    private static bool SamePrescription(WorkoutStepPrescription? left, WorkoutStepPrescription? right)
    {
        if (left is null || right is null) return left == right;
        if ((left with { Partition = null }) != (right with { Partition = null })) return false;
        var first = left.Partition;
        var second = right.Partition;
        return first is null || second is null ? first == second :
            first.Strategy == second.Strategy && first.RepeatCount == second.RepeatCount &&
            first.RestBetweenRepeats == second.RestBetweenRepeats && first.RepeatDetails.SequenceEqual(second.RepeatDetails);
    }

    private static void ValidateSequences(IEnumerable<int> sequences, string entity)
    {
        var values = sequences.ToArray();
        if (values.Any(sequence => sequence < 1) || values.Distinct().Count() != values.Length)
            throw new ArgumentException($"Workout {entity} sequences must be positive and unique.");
    }

    private static void ValidateIds<T>(IEnumerable<T?> ids, IEnumerable<T> existing, string entity) where T : struct
    {
        var requested = ids.OfType<T>().ToArray();
        var available = existing.ToHashSet();
        if (requested.Distinct().Count() != requested.Length || requested.Any(id => !available.Contains(id)))
            throw new ArgumentException($"Workout {entity} identifiers must be unique and belong to their existing parent.");
    }

    private static WorkIntentPrescription? CopyIntent(WorkIntentPrescription? intent) => intent is null ? null : intent with
    {
        TargetIntensity = CopyIntensity(intent.TargetIntensity)
    };

    private static TargetIntensity? CopyIntensity(TargetIntensity? intensity) => intensity is null ? null : intensity with
    {
        Range = intensity.Range is { } range ? range with { } : null,
        PaceTarget = intensity.PaceTarget is { } pace ? pace with { } : null
    };

    private static LoadTarget? CopyLoad(LoadTarget? load) => load is null ? null :
        LoadTarget.New(load.Value, load.Type, load.Unit, load.LoadReference is { } reference ? reference with { } : null, load.ReferenceRepMax);

    private static WorkoutStepPrescription CopyPrescription(WorkoutStepPrescription source,
        IReadOnlyList<EquipmentConfigurationOverride>? equipment = null, IReadOnlyList<RepExecutionOverride>? execution = null,
        IReadOnlyList<WorkoutAssistanceOverride>? assistance = null) =>
        WorkoutStepPrescription.New(
            source.WorkTarget is { } work ? work with { } : null, CopyLoad(source.LoadTarget),
            source.RestAfterStep is { } rest ? rest with { } : null,
            source.TimeConstraint is { } time ? time with { } : null,
            source.EstimatedStepDuration is { } duration ? duration with { } : null,
            source.Partition is { } partition ? partition with
            {
                RestBetweenRepeats = partition.RestBetweenRepeats is { } between ? between with { } : null,
                RepeatDetails = partition.RepeatDetails.Select(repeat => repeat with
                {
                    WorkTarget = repeat.WorkTarget is { } target ? target with { } : null,
                    LoadTarget = CopyLoad(repeat.LoadTarget),
                    TargetIntensity = CopyIntensity(repeat.TargetIntensity),
                    RestAfterRepeat = repeat.RestAfterRepeat is { } repeatRest ? repeatRest with { } : null
                }).ToArray()
            } : null,
            CopyIntent(source.IntentOverride), source.SideExecution, source.Notes,
            (equipment ?? source.EquipmentConfigurationOverrides).Select(item => new EquipmentConfigurationOverride(
                EquipmentConfiguration.New(item.Configuration.EquipmentId, item.Configuration.Quantity,
                    item.Configuration.Measurement is { } measurement ? measurement with { } : null,
                    item.Configuration.Usage, item.Configuration.IsQuantityFixed), item.ExerciseStepId)).ToArray(),
            execution ?? source.ExecutionOverrides, assistance ?? source.AssistanceOverrides);
}



