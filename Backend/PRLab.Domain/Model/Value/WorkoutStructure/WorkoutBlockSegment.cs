using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Domain.Model.Value.WorkoutValue;

public sealed partial record WorkoutBlockSegment
{
    public WorkoutBlockSegmentId Id { get; init; }

    public WorkoutBlockId WorkoutBlockId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int Sequence { get; private set; }

    public WorkMode WorkMode { get; private set; }

    public WorkIntentPrescription Intent { get; private set; } = null!;

    public WorkoutScoreType ScoreType { get; private set; }

    public TimeConstraint? TimeConstraint { get; private set; }

    public IntervalPrescription? IntervalPrescription { get; private set; }

    public EstimatedDuration? EstimatedSegmentDuration { get; private set; }

    public RestTarget? RestAfterStep { get; private set; }

    public RestTarget? RestAfterSegment { get; private set; }

    private readonly List<WorkoutBlockSegmentStep> steps = [];

    public IReadOnlyCollection<WorkoutBlockSegmentStep> Steps => steps
        .OrderBy(step => step.Sequence)
        .ToList();

    private WorkoutBlockSegment()
    {
        // EF Core
    }

    private WorkoutBlockSegment(
        WorkoutBlockSegmentId id,
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkMode workMode,
        WorkIntentPrescription intent,
        WorkoutScoreType scoreType,
        TimeConstraint? timeConstraint,
        IntervalPrescription? intervalPrescription,
        EstimatedDuration? estimatedSegmentDuration,
        RestTarget? restAfterStep,
        RestTarget? restAfterSegment)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Workout block segment id cannot be empty.", nameof(id));
        }

        if (workoutBlockId.Value == Guid.Empty)
        {
            throw new ArgumentException("Workout block id cannot be empty.", nameof(workoutBlockId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Workout block segment name cannot be empty.", nameof(name));
        }

        if (sequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.", nameof(sequence));
        }

        ArgumentNullException.ThrowIfNull(intent);

        ValidateIntervalPrescription(
            workMode,
            intervalPrescription);

        Id = id;
        WorkoutBlockId = workoutBlockId;
        Name = name.Trim();
        Sequence = sequence;
        WorkMode = workMode;
        Intent = intent;
        ScoreType = scoreType;
        TimeConstraint = timeConstraint;
        IntervalPrescription = intervalPrescription;
        RestAfterSegment = restAfterSegment;
        RestAfterStep = restAfterStep;
        EstimatedSegmentDuration = estimatedSegmentDuration;
    }

    public static WorkoutBlockSegment New(
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkMode workMode,
        WorkIntentPrescription intent,
        WorkoutScoreType scoreType,
        TimeConstraint? timeConstraint = null,
        IntervalPrescription? intervalPrescription = null,
        EstimatedDuration? estimatedSegmentDuration = null,
        RestTarget? restAfterStep = null,
        RestTarget? restAfterSegment = null)
    {
        return new WorkoutBlockSegment(
            WorkoutBlockSegmentId.New(),
            workoutBlockId,
            name,
            sequence,
            workMode,
            intent,
            scoreType,
            timeConstraint,
            intervalPrescription,
            estimatedSegmentDuration,
            restAfterStep,
            restAfterSegment);
    }
    
    public static WorkoutBlockSegment NewWithId(
        WorkoutBlockSegmentId id,
        WorkoutBlockId workoutBlockId,
        string name,
        int sequence,
        WorkMode workMode,
        WorkIntentPrescription intent,
        WorkoutScoreType scoreType,
        TimeConstraint? timeConstraint = null,
        IntervalPrescription? intervalPrescription = null,
        EstimatedDuration? estimatedSegmentDuration = null,
        RestTarget? restAfterStep = null,
        RestTarget? restAfterSegment = null)
    {
        return new WorkoutBlockSegment(
            id,
            workoutBlockId,
            name,
            sequence,
            workMode,
            intent,
            scoreType,
            timeConstraint,
            intervalPrescription,
            estimatedSegmentDuration,
            restAfterStep,
            restAfterSegment);
    }
    
    public void ChangeSequence(int sequence)
    {
        if (sequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.", nameof(sequence));
        }

        Sequence = sequence;
    }

    public void ChangeRestAfterSegment(RestTarget restAfterSegment)
    {
        ArgumentNullException.ThrowIfNull(restAfterSegment);

        RestAfterSegment = restAfterSegment;
    }

    public void RemoveRestAfterSegment()
    {
        RestAfterSegment = null;
    }

    private static void ValidateIntervalPrescription(
        WorkMode workMode,
        IntervalPrescription? intervalPrescription)
    {
        if (workMode == WorkMode.Intervals && intervalPrescription is null)
        {
            throw new ArgumentException(
                "Interval work mode requires an interval prescription.",
                nameof(intervalPrescription));
        }

        if (workMode != WorkMode.Intervals && intervalPrescription is not null)
        {
            throw new ArgumentException(
                "Interval prescription should only be set for interval work mode.",
                nameof(intervalPrescription));
        }
    }

}
