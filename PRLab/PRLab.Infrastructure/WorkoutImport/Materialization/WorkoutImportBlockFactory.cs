using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Infrastructure.WorkoutImport.Diagnostics;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

internal sealed class WorkoutImportBlockFactory(
    ExerciseSeedCatalog exerciseCatalog)
{
    public WorkoutBlock CreateFromDraftRows(
        IReadOnlyList<WorkoutImportRowDraft> draftRows,
        User user)
    {
        ArgumentNullException.ThrowIfNull(draftRows);
        ArgumentNullException.ThrowIfNull(user);

        if (draftRows.Count == 0)
        {
            throw new ArgumentException(
                "At least one draft row is required.",
                nameof(draftRows));
        }

        var block = WorkoutBlock.NewImported(
            "General Training",
            WorkoutBlockType.Custom,
            user,
            BlockRepeatPrescription.Once());

        for (var sequence = 0;
             sequence < draftRows.Count;
             sequence++)
        {
            var segment = CreateSegmentFromRow(
                block.Id,
                sequence+1,
                draftRows[sequence]);

            block.AddSegment(segment);
        }

        return block;
    }

    public WorkoutBlock CreateFromBlockDraft(
        WorkoutBlockImportDraft draftBlock,
        User user)
    {
        ArgumentNullException.ThrowIfNull(draftBlock);
        ArgumentNullException.ThrowIfNull(user);

        if (string.IsNullOrWhiteSpace(draftBlock.Name))
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidBlock,
                "An explicit workout block requires a name.");
        }

        var type = draftBlock.BlockType ?? WorkoutBlockType.Custom;

        var repeatPrescription =
            CreateBlockRepeatPrescription(draftBlock);

        var block = WorkoutBlock.NewImported(
            draftBlock.Name,
            type,
            user,
            repeatPrescription);

        var defaultIntensity =
            ResolveBlockIntensity(draftBlock);

        var orderedSegments =
            draftBlock.Segments
                .OrderBy(segment => segment.Order ?? int.MaxValue)
                .ToList();

        for (var segmentIndex = 0;
             segmentIndex < orderedSegments.Count;
             segmentIndex++)
        {
            var segment = CreateSegmentFromDraft(
                block.Id,
                segmentIndex + 1,
                orderedSegments[segmentIndex],
                defaultIntensity);

            block.AddSegment(segment);
        }

        return block;
    }

    private static BlockRepeatPrescription CreateBlockRepeatPrescription(
        WorkoutBlockImportDraft draftBlock)
    {
        try
        {
            return CreateRepeatPrescription(draftBlock);
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Block '{draftBlock.Name}' has an invalid repeat prescription: {exception.Message}",
                exception);
        }
    }

    private static BlockRepeatPrescription CreateRepeatPrescription(
        WorkoutBlockImportDraft draftBlock)
    {
        var restBetweenRepeats =
            draftBlock.RestBetweenRepeatsSeconds is { } seconds
                ? RestTarget.SecondsDuration(seconds)
                : null;

        if (draftBlock.RepeatCount == 1 &&
            restBetweenRepeats is null)
        {
            return BlockRepeatPrescription.Once();
        }

        return BlockRepeatPrescription.Repeat(
            repeatCount: draftBlock.RepeatCount,
            prepareTime: null,
            restAfterBlock: null,
            restBetweenRepeats: restBetweenRepeats,
            estimatedRepeatDuration: null);
    }

    private WorkoutBlockSegment CreateSegmentFromDraft(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        TargetIntensity? defaultIntensity = null)
    {
        var workMode =
            ResolveWorkMode(draftSegment);

        var workIntent =
            draftSegment.WorkIntent ?? WorkIntent.Normal;

        var intensity = draftSegment.DraftIntensity ?? defaultIntensity;

        var segment = CreateSegment(
            blockId,
            sequence,
            draftSegment,
            workMode,
            workIntent,
            intensity);

        AddSteps(
            segment,
            draftSegment.Steps);

        return segment;
    }

    private WorkoutBlockSegment CreateSegmentFromRow(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutImportRowDraft draftRow)
    {
        ArgumentNullException.ThrowIfNull(draftRow);

        if (draftRow.Steps.Count == 0)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidDraft,
                $"Row '{draftRow.SourceReference}' has no executable steps.");
        }

        var name = ResolveRowSegmentName(draftRow);

        var segment = WorkoutBlockSegment.FixedWork(
            blockId,
            name,
            sequence,
            WorkIntent.Normal,
            null);

        AddSteps(segment, draftRow.Steps);

        return segment;
    }

    private static WorkoutBlockSegment CreateSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkMode workMode,
        WorkIntent workIntent,
        TargetIntensity? intensity)
    {
        return workMode switch
        {
            WorkMode.FixedWork =>
                WorkoutBlockSegment.FixedWork(
                    blockId,
                    draftSegment.Name,
                    sequence,
                    workIntent,
                    intensity),

            WorkMode.ForTime =>
                throw new NotImplementedException(
                    "ForTime segment materialization is not implemented."),

            WorkMode.MaxWorkInTime =>
                throw new NotImplementedException(
                    "MaxWorkInTime segment materialization is not implemented."),

            WorkMode.ForTimeWithCap =>
                throw new NotImplementedException(
                    "ForTimeWithCap segment materialization is not implemented."),

            WorkMode.Intervals =>
                throw new NotImplementedException(
                    "Interval segment materialization is not implemented."),

            _ =>
                throw new WorkoutImportMaterializationException(
                    WorkoutImportMaterializationIssueCode.InvalidSegment,
                    $"Segment '{draftSegment.Name}' has unsupported work mode '{workMode}'.")
        };
    }

    private void AddSteps(
        WorkoutBlockSegment segment,
        IReadOnlyList<WorkoutStepImportDraft> draftSteps)
    {
        var orderedSteps =
            draftSteps
                .OrderBy(step => step.Order ?? int.MaxValue)
                .ToList();

        for (var sequence = 0;
             sequence < orderedSteps.Count;
             sequence++)
        {
            var step = CreateStepFromDraft(
                segment.Id,
                sequence + 1,
                orderedSteps[sequence]);

            segment.AddStep(step);
        }
    }

    private WorkoutBlockSegmentStep CreateStepFromDraft(
        WorkoutBlockSegmentId segmentId,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        return draftStep.StepKind switch
        {
            WorkoutStepKind.Exercise =>
                CreateExerciseStep(
                    segmentId,
                    sequence,
                    draftStep),

            WorkoutStepKind.Rest =>
                CreateRestStep(
                    segmentId,
                    sequence,
                    draftStep),

            WorkoutStepKind.Instruction =>
                CreateInstructionStep(
                    segmentId,
                    sequence,
                    draftStep),

            _ =>
                throw new WorkoutImportMaterializationException(
                    WorkoutImportMaterializationIssueCode.InvalidStep,
                    $"Step '{draftStep.SourceText}' has unsupported kind '{draftStep.StepKind}'.")
        };
    }

    private WorkoutBlockSegmentStep CreateExerciseStep(
        WorkoutBlockSegmentId segmentId,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        if (draftStep.ExerciseId is not { } exerciseId || exerciseId.Value == Guid.Empty)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidDraft,
                $"Exercise step '{draftStep.ExerciseName ?? draftStep.SourceText}' requires a valid ExerciseId.");
        }

        var exercise = ResolveExercise(exerciseId, draftStep);

        var prescription =
            CreateWorkoutStepPrescriptionFromDraft(draftStep);

        return WorkoutBlockSegmentStep.NewExerciseStep(
            segmentId,
            exercise,
            sequence,
            prescription,
            notes: draftStep.Notes);
    }

    private static WorkoutBlockSegmentStep CreateRestStep(
        WorkoutBlockSegmentId segmentId,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        var rest = draftStep.Rest ?? throw new WorkoutImportMaterializationException(
            WorkoutImportMaterializationIssueCode.InvalidPrescription,
            $"Rest step '{draftStep.SourceText}' requires a rest prescription.");
        var restTarget = CreateRestTarget(rest, draftStep.SourceText);

        return WorkoutBlockSegmentStep.NewRestStep(
            segmentId,
            restTarget,
            sequence,
            notes: draftStep.Notes);
    }

    private static WorkoutBlockSegmentStep CreateInstructionStep(
        WorkoutBlockSegmentId segmentId,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        if (string.IsNullOrWhiteSpace(draftStep.Notes))
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidStep,
                $"Instruction step '{draftStep.SourceText}' requires instruction text.");
        }

        return WorkoutBlockSegmentStep.NewInstructionStep(
            segmentId,
            draftStep.Notes,
            sequence);
    }

    private static WorkMode ResolveWorkMode(
        WorkoutSegmentImportDraft draftSegment)
    {
        if (draftSegment.WorkMode is { } workMode)
        {
            return workMode;
        }

        if (draftSegment.WorkWindowSeconds.HasValue ||
            draftSegment.TimeCapSeconds.HasValue ||
            draftSegment.IntervalSeconds.HasValue)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidSegment,
                $"Segment '{draftSegment.Name}' has timing constraints but no resolved work mode.");
        }

        return WorkMode.FixedWork;
    }

    private static string ResolveRowSegmentName(
        WorkoutImportRowDraft draftRow)
    {
        var exerciseNames =
            draftRow.ExerciseInterpretations
                .Select(interpretation => interpretation.Exercise.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        return exerciseNames.Count > 0
            ? string.Join(" / ", exerciseNames)
            : "Training Segment";
    }

    private static TargetIntensity? ResolveBlockIntensity(
        WorkoutBlockImportDraft draftBlock) =>
        draftBlock.Intensity is { } level
            ? TargetIntensity.Qualitative(level)
            : null;

    private static WorkoutStepPrescription CreateWorkoutStepPrescriptionFromDraft(
        WorkoutStepImportDraft draftStep)
    {
        if (draftStep.Cadence?.IntervalSeconds is not null)
        {
            throw new NotImplementedException(
                $"Interval scheduling for '{draftStep.SourceText}' is not implemented.");
        }

        try
        {
            var partition = draftStep.Partition;
            var partitionRest = partition?.RestBetweenRepeats;
            var rest = partitionRest is null ? null : CreateRestTarget(partitionRest, draftStep.SourceText);
            var notes = draftStep.Notes;
            if (partition?.Strategy == WorkPartitionStrategy.SplitAnyhow && rest is not null)
            {
                // The domain does not store structured rest for split-anyhow partitions.
                var restCue = WorkoutImportSemanticLog.FormatRest(partitionRest!);
                notes = string.Join("\n", new[] { notes, $"Between partitions: {restCue}" }.OfType<string>());
            }

            return WorkoutStepPrescription.New(
                workTarget: CreateWorkTarget(draftStep.Work),
                loadTarget: CreateLoadTarget(draftStep.Load),
                restAfterStep: draftStep.Rest is null ? null : CreateRestTarget(draftStep.Rest, draftStep.SourceText),
                partition: partition is null ? null : CreateWorkPartition(partition, rest, draftStep.SourceText),
                intentOverride: draftStep.Rate is { } rate
                    ? WorkIntentPrescription.New(WorkIntent.Normal, rate.ToTargetIntensity())
                    : null,
                notes: notes);
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Step '{draftStep.SourceText}' has an invalid prescription: {exception.Message}",
                exception);
        }
    }

    private static WorkTarget? CreateWorkTarget(WorkoutWorkImportDraft? work) =>
        work is null ? null : WorkTarget.New(work.Value, work.TargetType, work.Scope);

    private static LoadTarget? CreateLoadTarget(WorkoutLoadImportDraft? load) =>
        load is null ? null : LoadTarget.ExternalLoad(load.Value, load.Unit);

    private static WorkPartitionPrescription CreateWorkPartition(
        WorkoutWorkPartitionImportDraft partition,
        RestTarget? rest,
        string sourceText) =>
        partition.Strategy switch
        {
            WorkPartitionStrategy.Repeated => WorkPartitionPrescription.Repeated(
                partition.RepeatCount ?? throw new ArgumentException("Repeated work requires a repeat count."),
                rest),
            WorkPartitionStrategy.SplitAnyhow => WorkPartitionPrescription.SplitAnyhow(),
            WorkPartitionStrategy.Unbroken => WorkPartitionPrescription.Unbroken(),
            WorkPartitionStrategy.VariableRepeats => WorkPartitionPrescription.VariableRepeats(
                partition.RepeatDetails.Select((repeat, index) => WorkRepeatPrescription.New(
                    index + 1,
                    workTarget: CreateWorkTarget(repeat.Work),
                    loadTarget: CreateLoadTarget(repeat.Load),
                    targetIntensity: repeat.Rate?.ToTargetIntensity(),
                    restAfterRepeat: repeat.RestAfterRepeat is null ? null : CreateRestTarget(repeat.RestAfterRepeat, sourceText),
                    notes: repeat.Notes)).ToArray(),
                rest),
            _ => throw new ArgumentOutOfRangeException(nameof(partition.Strategy), partition.Strategy, null)
        };

    private static RestTarget CreateRestTarget(WorkoutRestImportDraft draftRest, string sourceText)
    {
        try
        {
            return CreateRestTargetFromDraft(draftRest);
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Rest step '{sourceText}' has an invalid {draftRest.Policy} prescription: {exception.Message}",
                exception);
        }
    }

    private static RestTarget CreateRestTargetFromDraft(WorkoutRestImportDraft draftRest)
    {
        return draftRest.Policy switch
        {
            RestPolicy.None =>
                RestTarget.None(),

            RestPolicy.Fixed =>
                RestTarget.Fixed(
                    RequireRestValue(
                        draftRest.Seconds,
                        nameof(draftRest.Seconds))),

            RestPolicy.NoMoreThan =>
                RestTarget.NoMoreThan(
                    RequireRestValue(
                        draftRest.MaximumSeconds,
                        nameof(draftRest.MaximumSeconds))),

            RestPolicy.AtLeast =>
                RestTarget.AtLeast(
                    RequireRestValue(
                        draftRest.MinimumSeconds,
                        nameof(draftRest.MinimumSeconds))),

            RestPolicy.Range =>
                RestTarget.Range(
                    RequireRestValue(
                        draftRest.MinimumSeconds,
                        nameof(draftRest.MinimumSeconds)),
                    RequireRestValue(
                        draftRest.MaximumSeconds,
                        nameof(draftRest.MaximumSeconds))),

            RestPolicy.AsNeeded =>
                RestTarget.AsNeeded(),

            RestPolicy.UntilRecovered =>
                RestTarget.UntilRecovered(),

            _ =>
                throw new ArgumentOutOfRangeException(
                    nameof(draftRest.Policy),
                    draftRest.Policy,
                    null)
        };
    }
    private static int RequireRestValue(
        int? value,
        string propertyName)
    {
        return value ?? throw new ArgumentException(
            $"Rest prescription requires {propertyName}.",
            propertyName);
    }

    private Exercise ResolveExercise(ExerciseId exerciseId, WorkoutStepImportDraft draftStep)
    {
        try
        {
            return exerciseCatalog.GetRequiredById(exerciseId);
        }
        catch (InvalidOperationException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.ExerciseNotFound,
                $"Exercise '{draftStep.ExerciseName ?? draftStep.SourceText}' ({exerciseId}) could not be resolved.",
                exception);
        }
    }
}
