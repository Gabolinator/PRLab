using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

internal sealed class WorkoutImportBlockFactory(
    WorkoutImportCatalogs catalogs)
{
    private readonly List<WorkoutImportMaterializationIssue> warnings = [];

    public IReadOnlyList<WorkoutImportMaterializationIssue> Warnings => warnings;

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
        var workMode = ResolveWorkMode(draftSegment);
        ValidateScheduling(draftSegment, workMode);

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

        if (draftRow.WorkWindows.Count > 0)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidSegment,
                $"Row '{draftRow.SourceReference}' has a work window without an associated segment draft.");
        }

        var segmentDraft = new WorkoutSegmentImportDraft
        {
            Name = ResolveRowSegmentName(draftRow),
            WorkMode = WorkMode.FixedWork,
            Steps = draftRow.Steps
        };

        return CreateSegmentFromDraft(blockId, sequence, segmentDraft);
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
                    intensity,
                    scoreType: draftSegment.ScoreType ?? WorkoutScoreType.Completed,
                    restAfterSegment: draftSegment.RestAfterSegmentSeconds is { } restSeconds
                        ? CreateRestTarget(new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = restSeconds }, draftSegment.Name)
                        : null),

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
                segment,
                sequence + 1,
                orderedSteps[sequence]);

            segment.AddStep(step);
        }
    }

    private WorkoutBlockSegmentStep CreateStepFromDraft(
        WorkoutBlockSegment segment,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        return draftStep.StepKind switch
        {
            WorkoutStepKind.Exercise =>
                CreateExerciseStep(
                    segment,
                    sequence,
                    draftStep),

            WorkoutStepKind.Rest =>
                CreateRestStep(
                    segment.Id,
                    sequence,
                    draftStep),

            WorkoutStepKind.Instruction =>
                CreateInstructionStep(
                    segment.Id,
                    sequence,
                    draftStep),

            _ =>
                throw new WorkoutImportMaterializationException(
                    WorkoutImportMaterializationIssueCode.InvalidStep,
                    $"Step '{draftStep.SourceText}' has unsupported kind '{draftStep.StepKind}'.")
        };
    }

    private WorkoutBlockSegmentStep CreateExerciseStep(
        WorkoutBlockSegment segment,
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

        WorkoutImportExerciseConfiguration.Validate(draftStep, exercise, catalogs.Equipment);
        var equipment = WorkoutImportEquipmentMapper.Resolve(draftStep, exercise, catalogs.Equipment);
        var prescription = CreateWorkoutStepPrescriptionFromDraft(draftStep, segment.Intent.WorkIntent, equipment);
        if (draftStep.Cadence?.Type.HasFlag(WorkoutCadenceType.SelfPaced) == true)
        {
            var warning = new WorkoutImportMaterializationIssue(
                WorkoutImportMaterializationIssueCode.NotImplemented,
                WorkoutImportMaterializationSeverity.Warning,
                $"'{exercise.Name}': the domain uses unscheduled timing and cannot store explicit self-paced intent.");
            if (!warnings.Contains(warning))
            {
                warnings.Add(warning);
            }
        }

        return WorkoutBlockSegmentStep.NewExerciseStep(
            segment.Id,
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
        if (draftStep.Partition is not null || draftStep.Execution is not null || draftStep.Cadence is not null)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.NotImplemented,
                $"Instruction '{draftStep.SourceText}' has structured work or execution information with no resolved exercise assignment.");
        }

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
        WorkoutStepImportDraft draftStep,
        WorkIntent segmentIntent,
        IReadOnlyList<PRLab.Domain.Model.Value.EquipmentConfigurationOverride> equipment)
    {
        try
        {
            var partition = draftStep.Partition;
            var partitionRest = partition?.RestBetweenRepeats;
            var rest = partitionRest is null ? null : CreateRestTarget(partitionRest, draftStep.SourceText);
            return WorkoutStepPrescription.New(
                workTarget: CreateWorkTarget(draftStep.Work),
                loadTarget: CreateExerciseLoadTarget(draftStep),
                restAfterStep: draftStep.Rest is null ? null : CreateRestTarget(draftStep.Rest, draftStep.SourceText),
                partition: partition is null ? null : CreateWorkPartition(partition, rest, draftStep.SourceText),
                intentOverride: draftStep.Rate is { } rate
                    ? WorkIntentPrescription.New(segmentIntent, CreateRateIntensity(rate))
                    : null,
                equipmentConfigurationOverrides: equipment);
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Step '{draftStep.SourceText}' has an invalid prescription: {exception.Message}",
                exception);
        }
    }

    private static void ValidateScheduling(WorkoutSegmentImportDraft segment, WorkMode mode)
    {
        var intervalStep = segment.Steps.FirstOrDefault(step =>
            step.Cadence?.IntervalSeconds is not null ||
            step.Cadence?.Type.HasFlag(WorkoutCadenceType.FixedInterval) == true);
        if (intervalStep is not null || segment.IntervalSeconds.HasValue || segment.IntervalScope.HasValue)
        {
            throw new NotImplementedException(
                $"Interval scheduling for '{intervalStep?.SourceText ?? segment.Name}' is not implemented.");
        }

        if (mode == WorkMode.FixedWork && (segment.TimeCapSeconds.HasValue || segment.WorkWindowSeconds.HasValue))
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidSegment,
                $"Fixed work segment '{segment.Name}' has an incompatible time cap or work window.");
        }
    }

    private static TargetIntensity CreateRateIntensity(WorkoutRateImportDraft rate) =>
        (rate.Metric, rate.Period) switch
        {
            (WorkoutRateMetric.Calories, WorkoutRatePeriod.Hour) => rate.ToTargetIntensity(),
            _ => throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.NotImplemented,
                $"No domain intensity mapping exists for {rate.Metric} per {rate.Period}.")
        };

    private static LoadTarget? CreateExerciseLoadTarget(WorkoutStepImportDraft step)
    {
        var flags =
            step.Attributes
                .Where(attribute => attribute.Type == WorkoutImportAttributeType.AddedLoad)
                .Select(attribute => attribute.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        if (flags.Length == 0)
        {
            return CreateLoadTarget(step.Load);
        }

        if (flags.Length != 1 || !bool.TryParse(flags[0], out var addedLoad) || addedLoad && step.Load is null)
        {
            throw new ArgumentException("An added load requires an unambiguous weight and unit.");
        }

        return addedLoad && step.Load is { } load
            ? LoadTarget.AddedBodyWeightLoad(load.Value, RequireWeightUnit(load))
            : CreateLoadTarget(step.Load);
    }

    private static WorkTarget? CreateWorkTarget(WorkoutWorkImportDraft? work) =>
        work switch
        {
            null => null,
            { SetCount: not null and not 1 } => throw new ArgumentException("Set count must be resolved into a partition or schedule."),
            _ => WorkTarget.New(work.Value, work.TargetType, work.Scope)
        };

    private static LoadTarget? CreateLoadTarget(WorkoutLoadImportDraft? load) =>
        load is null ? null : LoadTarget.ExternalLoad(load.Value, RequireWeightUnit(load));

    private static LoadUnit RequireWeightUnit(WorkoutLoadImportDraft load) =>
        load.Unit is LoadUnit.Kilogram or LoadUnit.Pound
            ? load.Unit
            : throw new ArgumentException($"Import load unit '{load.Unit}' is not an absolute weight unit.");

    private static WorkPartitionPrescription CreateWorkPartition(
        WorkoutWorkPartitionImportDraft partition,
        RestTarget? rest,
        string sourceText) =>
        partition.Strategy switch
        {
            WorkPartitionStrategy.Repeated when partition.RepeatDetails.Count == 0 => WorkPartitionPrescription.Repeated(
                partition.RepeatCount ?? throw new ArgumentException("Repeated work requires a repeat count."),
                rest),
            WorkPartitionStrategy.SplitAnyhow when HasNoRepeatData(partition) => WorkPartitionPrescription.SplitAnyhow(rest),
            WorkPartitionStrategy.Unbroken when HasNoRepeatData(partition) && rest is null => WorkPartitionPrescription.Unbroken(),
            WorkPartitionStrategy.VariableRepeats when partition.RepeatCount is null ||
                partition.RepeatCount == partition.RepeatDetails.Count => WorkPartitionPrescription.VariableRepeats(
                partition.RepeatDetails.Select((repeat, index) => WorkRepeatPrescription.New(
                    index + 1,
                    workTarget: CreateWorkTarget(repeat.Work),
                    loadTarget: CreateLoadTarget(repeat.Load),
                    targetIntensity: repeat.Rate is { } rate ? CreateRateIntensity(rate) : null,
                    restAfterRepeat: repeat.RestAfterRepeat is null ? null : CreateRestTarget(repeat.RestAfterRepeat, sourceText),
                    notes: repeat.Notes)).ToArray(),
                rest),
            _ => throw new ArgumentException($"Invalid repeat data for partition strategy '{partition.Strategy}'.")
        };

    private static bool HasNoRepeatData(WorkoutWorkPartitionImportDraft partition) =>
        partition.RepeatCount is null && partition.RepeatDetails.Count == 0;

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
            return catalogs.Exercises.GetRequiredById(exerciseId);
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
