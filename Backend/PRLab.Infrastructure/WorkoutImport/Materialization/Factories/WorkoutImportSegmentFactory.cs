using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Validation;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

internal sealed class WorkoutImportSegmentFactory(WorkoutImportStepFactory stepFactory)
{
    public WorkoutBlockSegment CreateSegmentFromDraft(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        IReadOnlyList<MeasurementTarget>? defaultIntensity = null)
    {
        var workMode = ResolveWorkMode(draftSegment);
        ValidateScheduling(draftSegment, workMode);

        var workIntent =
            draftSegment.WorkIntent ?? WorkIntent.Normal;

        var intensity = (defaultIntensity ?? []).Where(target => !draftSegment.MeasurementTargets.Any(item => item.Type == target.Type && item.Aggregation == target.Aggregation)).Concat(draftSegment.MeasurementTargets).ToArray();
        var scoreType = ResolveScoreType(draftSegment, workMode);
        var restAfterSegment = workMode is WorkMode.FixedWork or WorkMode.MaxWorkInTime or WorkMode.Intervals
            ? CreateRestAfterSegment(draftSegment)
            : null;

        var segment = CreateSegment(
            blockId,
            sequence,
            draftSegment,
            workMode,
            workIntent,
            intensity,
            scoreType,
            restAfterSegment);

        AddSteps(
            segment,
            draftSegment.Steps);

        return segment;
    }

    public WorkoutBlockSegment CreateSegmentFromRow(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutImportRowDraft draftRow)
    {
        ArgumentNullException.ThrowIfNull(draftRow);

        if (draftRow.Steps.Count == 0)
        {
            throw WorkoutImportMaterializationException.InvalidDraft(
                $"Row '{draftRow.SourceReference}' has no executable steps.");
        }

        if (draftRow.WorkWindows.Count > 0)
        {
            throw WorkoutImportMaterializationException.InvalidSegment(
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
        IReadOnlyList<MeasurementTarget> intensity,
        WorkoutScoreType scoreType,
        RestTarget? restAfterSegment) =>
        workMode switch
        {
            WorkMode.FixedWork => CreateFixedWorkSegment(
                blockId,
                sequence,
                draftSegment.Name,
                workIntent,
                intensity,
                scoreType,
                restAfterSegment),

            WorkMode.MaxWorkInTime => CreateMaxWorkInTimeSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                scoreType,
                restAfterSegment),

            WorkMode.ForTime => CreateForTimeSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                scoreType),

            WorkMode.ForTimeWithCap => CreateForTimeWithCapSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                scoreType),

            WorkMode.Intervals => CreateIntervalSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                scoreType,
                restAfterSegment),

            _ => throw UnsupportedWorkMode(draftSegment, workMode)
        };

    private static WorkoutBlockSegment CreateFixedWorkSegment(
        WorkoutBlockId blockId,
        int sequence,
        string name,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        WorkoutScoreType scoreType,
        RestTarget? restAfterSegment) =>
        WorkoutBlockSegment.FixedWork(
            blockId,
            name,
            sequence,
            workIntent,
            intensity,
            scoreType: scoreType,
            restAfterSegment: restAfterSegment);

    private static RestTarget? CreateRestAfterSegment(
        WorkoutSegmentImportDraft draftSegment)
    {
        if (draftSegment.RestAfterSegmentSeconds is not { } seconds)
        {
            return null;
        }

        return WorkoutImportTargetFactory.CreateRestTarget(
            new WorkoutRestImportDraft
            {
                Policy = RestPolicy.Fixed,
                Seconds = seconds
            },
            draftSegment.Name);
    }

    private static WorkoutBlockSegment CreateMaxWorkInTimeSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        WorkoutScoreType scoreType,
        RestTarget? restAfterSegment) =>
        WorkoutBlockSegment.MaxWorkInTime(
            blockId,
            draftSegment.Name,
            sequence,
            duration: TimeSpan.FromSeconds(draftSegment.WorkWindowSeconds!.Value),
            scoreType: scoreType,
            intent: workIntent,
            measurementTargets: intensity,
            restAfterSegment: restAfterSegment);

    private static WorkoutBlockSegment CreateForTimeSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        WorkoutScoreType scoreType) =>
        throw WorkoutImportMaterializationException.NotImplemented(
            "ForTime segment materialization is not implemented.");

    private static WorkoutBlockSegment CreateForTimeWithCapSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        WorkoutScoreType scoreType) =>
        throw WorkoutImportMaterializationException.NotImplemented(
            "ForTimeWithCap segment materialization is not implemented.");

    private static WorkoutBlockSegment CreateIntervalSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        WorkoutScoreType scoreType,
        RestTarget? restAfterSegment)
    {
        if (draftSegment.IntervalSeconds is not { } seconds ||
            seconds <= 0)
        {
            throw WorkoutImportMaterializationException.InvalidSegment(
                $"Interval segment '{draftSegment.Name}' requires a positive interval duration.");
        }

        var duration = TimeSpan.FromSeconds(seconds);

        return draftSegment.IntervalScope switch
        {
            IntervalScope.PerBlockRepeat => CreatePerBlockRepeatIntervalSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                duration,
                scoreType,
                restAfterSegment),

            IntervalScope.PerStep => CreatePerStepIntervalSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                duration,
                scoreType,
                restAfterSegment),

            IntervalScope.PerSegment => CreatePerSegmentIntervalSegment(
                blockId,
                sequence,
                draftSegment,
                workIntent,
                intensity,
                duration,
                scoreType,
                restAfterSegment),

            _ => throw WorkoutImportMaterializationException.InvalidSegment(
                $"Invalid interval scope '{draftSegment.IntervalScope}' for segment '{draftSegment.Name}'.")
        };
    }

    private static WorkoutBlockSegment CreatePerSegmentIntervalSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent, 
        IReadOnlyList<MeasurementTarget> intensity,
        TimeSpan duration,
        WorkoutScoreType scoreType, 
        RestTarget? restAfterSegment)
      =>  throw WorkoutImportMaterializationException.NotImplemented(
    $"PerSegment interval materialization for segment '{draftSegment.Name}' is not implemented.");

    private static WorkoutBlockSegment CreatePerBlockRepeatIntervalSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        TimeSpan duration,
        WorkoutScoreType scoreType,
        RestTarget? restAfterSegment) =>
        WorkoutBlockSegment.EveryXForBlockRepeat(
            blockId,
            draftSegment.Name,
            sequence,
            workIntent,
            intensity,
            duration,
            scoreType: scoreType,
            restAfterSegment: restAfterSegment);
    
    private static WorkoutBlockSegment CreatePerStepIntervalSegment(
        WorkoutBlockId blockId,
        int sequence,
        WorkoutSegmentImportDraft draftSegment,
        WorkIntent workIntent,
        IReadOnlyList<MeasurementTarget> intensity,
        TimeSpan duration,
        WorkoutScoreType scoreType,
        RestTarget? restAfterSegment) =>
        throw WorkoutImportMaterializationException.NotImplemented(
            $"PerStep interval materialization for segment '{draftSegment.Name}' is not implemented.");
    
    private static WorkoutScoreType ResolveScoreType(
        WorkoutSegmentImportDraft draftSegment,
        WorkMode workMode)
    {
        if (draftSegment.ScoreType is { } scoreType)
        {
            return scoreType;
        }

        return workMode switch
        {
            WorkMode.FixedWork =>
                WorkoutScoreType.Completed,

            WorkMode.ForTime =>
                WorkoutScoreType.TimeToComplete,

            WorkMode.ForTimeWithCap =>
                WorkoutScoreType.TimeToComplete,

            WorkMode.MaxWorkInTime =>
                WorkoutScoreType.CompletedRoundsAndExtraReps,

            WorkMode.Intervals =>
                WorkoutScoreType.Completed,

            _ => throw UnsupportedWorkMode(draftSegment, workMode)
        };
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
            throw WorkoutImportMaterializationException.InvalidSegment(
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

    private static void ValidateScheduling(WorkoutSegmentImportDraft segment, WorkMode mode)
    {
        ValidateIntervalScheduling(segment);

        if (mode == WorkMode.MaxWorkInTime)
        {
            if (segment.TimeCapSeconds.HasValue)
            {
                throw WorkoutImportMaterializationException.InvalidSegment(
                    $"MaxWorkInTime segment '{segment.Name}' has an incompatible time cap.");
            }

            if (segment.WorkWindowSeconds is null or <= 0)
            {
                throw WorkoutImportMaterializationException.InvalidSegment(
                    $"MaxWorkInTime segment '{segment.Name}' requires a positive work window duration.");
            }
        }

        if (mode == WorkMode.FixedWork && (segment.TimeCapSeconds.HasValue || segment.WorkWindowSeconds.HasValue))
        {
            throw WorkoutImportMaterializationException.InvalidSegment(
                $"Fixed work segment '{segment.Name}' has an incompatible time cap or work window.");
        }
    }

    private static void ValidateIntervalScheduling(
        WorkoutSegmentImportDraft segment)
    {
        if (WorkoutImportIntervalValidation.GetSegmentIssue(segment)
            is { } issue)
        {
            throw WorkoutImportMaterializationException.InvalidSegment(
                issue);
        }
    }

    private static WorkoutImportMaterializationException UnsupportedWorkMode(
        WorkoutSegmentImportDraft draftSegment,
        WorkMode workMode) =>
        WorkoutImportMaterializationException.InvalidSegment(
            $"Segment '{draftSegment.Name}' has unsupported work mode '{workMode}'.");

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
            var step = stepFactory.CreateStepFromDraft(
                segment,
                sequence + 1,
                orderedSteps[sequence]);

            segment.AddStep(step);
        }
    }
}
