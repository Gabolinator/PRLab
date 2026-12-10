using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Domain.Model.Value.WorkoutValue;

public sealed partial record WorkoutBlockSegment
{
    public static WorkoutBlockSegment ForTime(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TargetIntensity? targetIntensity = null,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.ForTime,
            WorkIntentPrescription.ForTime(targetIntensity),
            WorkoutScoreType.TimeToComplete,
            timeConstraint: null,
            intervalPrescription: null,
            estimatedDuration,
            restAfterStep,
            restAfterSegment);
    }

    public static WorkoutBlockSegment ForTimeWithCap(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TimeSpan cap,
        TargetIntensity? targetIntensity = null,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.ForTimeWithCap,
            WorkIntentPrescription.ForTime(targetIntensity),
            WorkoutScoreType.TimeToComplete,
            TimeConstraint.Cap(cap),
            intervalPrescription: null,
            estimatedDuration,
            restAfterStep,
            restAfterSegment);
    }

    public static WorkoutBlockSegment Amrap(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TimeSpan duration,
        WorkIntent intent = WorkIntent.MaxEffort,
        TargetIntensity? targetIntensity = null,
        WorkoutScoreType scoreType = WorkoutScoreType.CompletedRoundsAndExtraReps,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.MaxWorkInTime,
            WorkIntentPrescription.New(intent, targetIntensity),
            scoreType,
            TimeConstraint.Window(duration),
            intervalPrescription: null,
            estimatedDuration,
            restAfterStep,
            restAfterSegment);
    }

    public static WorkoutBlockSegment MaxCaloriesInTime(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TimeSpan duration,
        WorkIntent intent = WorkIntent.MaxEffort,
        TargetIntensity? targetIntensity = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return MaxWorkInTime(
            workoutBlockId,
            name,
            sequence,
            duration,
            WorkoutScoreType.Calories,
            intent,
            targetIntensity,
            restAfterSegment,
            restAfterStep);
    }

    public static WorkoutBlockSegment MaxDistanceInTime(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TimeSpan duration,
        WorkIntent intent = WorkIntent.MaxEffort,
        TargetIntensity? targetIntensity = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return MaxWorkInTime(
            workoutBlockId,
            name,
            sequence,
            duration,
            WorkoutScoreType.Distance,
            intent,
            targetIntensity,
            restAfterSegment,
            restAfterStep);
    }

    public static WorkoutBlockSegment MaxRepsInTime(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TimeSpan duration,
        WorkIntent intent = WorkIntent.MaxEffort,
        TargetIntensity? targetIntensity = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return MaxWorkInTime(
            workoutBlockId,
            name,
            sequence,
            duration,
            WorkoutScoreType.TotalReps,
            intent,
            targetIntensity,
            restAfterSegment,
            restAfterStep);
    }

    public static WorkoutBlockSegment MaxWorkInTime(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        TimeSpan duration,
        WorkoutScoreType scoreType,
        WorkIntent intent = WorkIntent.MaxEffort,
        TargetIntensity? targetIntensity = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.MaxWorkInTime,
            WorkIntentPrescription.New(intent, targetIntensity),
            scoreType,
            TimeConstraint.Window(duration),
            intervalPrescription: null,
            estimatedSegmentDuration: null,
            restAfterStep,
            restAfterSegment);
    }

    public static WorkoutBlockSegment ForQuality(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkMode workMode = WorkMode.FixedWork,
        WorkoutScoreType scoreType = WorkoutScoreType.Quality,
        TargetIntensity? targetIntensity = null,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            workMode,
            WorkIntentPrescription.ForQuality(targetIntensity),
            scoreType,
            timeConstraint: null,
            intervalPrescription: null,
            estimatedDuration,
            restAfterStep,
            restAfterSegment);
    }

    public static WorkoutBlockSegment FixedWork(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkIntent intent,
        TargetIntensity? targetIntensity = null,
        WorkoutScoreType scoreType = WorkoutScoreType.Completed,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        RestTarget? restAfterStep = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.FixedWork,
            WorkIntentPrescription.New(intent, targetIntensity),
            scoreType,
            timeConstraint: null,
            intervalPrescription: null,
            estimatedDuration,
            restAfterStep,
            restAfterSegment);
    }

    public static WorkoutBlockSegment StepIntervals(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkIntent intent,
        TargetIntensity? targetIntensity,
        int stepIntervalSeconds,
        RestTarget? restAfterStepInterval = null,
        WorkoutScoreType scoreType = WorkoutScoreType.Completed,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null)
    {
        if (stepIntervalSeconds <= 0)
        {
            throw new ArgumentException(
                "Step interval seconds must be greater than zero.",
                nameof(stepIntervalSeconds));
        }

        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.Intervals,
            WorkIntentPrescription.New(intent, targetIntensity),
            scoreType,
            timeConstraint: null,
            intervalPrescription: NewIntervalPrescription(
                TimeSpan.FromSeconds(stepIntervalSeconds),
                IntervalScope.PerStep),
            estimatedDuration,
            restAfterStepInterval,
            restAfterSegment);
    }

    public static WorkoutBlockSegment EveryXOnTheX(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkIntent intent,
        TargetIntensity? targetIntensity,
        TimeSpan interval,
        IntervalScope scope = IntervalScope.PerStep,
        RestTarget? restAfterStepInterval = null,
        WorkoutScoreType scoreType = WorkoutScoreType.Completed,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        bool startsOnClock = true)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            WorkMode.Intervals,
            WorkIntentPrescription.New(intent, targetIntensity),
            scoreType,
            timeConstraint: null,
            intervalPrescription: NewIntervalPrescription(
                interval,
                scope,
                startsOnClock),
            estimatedDuration,
            restAfterStepInterval,
            restAfterSegment);
    }

    public static WorkoutBlockSegment EveryXForBlockRepeat(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkIntent intent,
        TargetIntensity? targetIntensity,
        TimeSpan interval,
        WorkoutScoreType scoreType = WorkoutScoreType.Completed,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null,
        bool startsOnClock = true)
    {
        return EveryXOnTheX(
            workoutBlockId,
            name,
            sequence,
            intent,
            targetIntensity,
            interval,
            scope: IntervalScope.PerBlockRepeat,
            restAfterStepInterval: null,
            scoreType,
            estimatedDuration,
            restAfterSegment,
            startsOnClock);
    }

    public static WorkoutBlockSegment Emom(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkIntent intent,
        TargetIntensity? targetIntensity,
        WorkoutScoreType scoreType = WorkoutScoreType.Completed,
        EstimatedDuration? estimatedDuration = null,
        RestTarget? restAfterSegment = null)
    {
        return EveryXOnTheX(
            workoutBlockId,
            name,
            sequence,
            intent,
            targetIntensity,
            TimeSpan.FromMinutes(1),
            scope: IntervalScope.PerStep,
            restAfterStepInterval: null,
            scoreType,
            estimatedDuration,
            restAfterSegment);
    }

    private static IntervalPrescription NewIntervalPrescription(
        TimeSpan duration,
        IntervalScope scope,
        bool startsOnClock = true)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentException("Interval duration must be greater than zero.", nameof(duration));
        }

        return new IntervalPrescription
        {
            Duration = duration,
            Scope = scope,
            StartsOnClock = startsOnClock
        };
    }
}
