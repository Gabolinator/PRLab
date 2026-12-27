using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Domain.Model.Value.Prescription.Workout;

public sealed record WorkoutStepPrescription
{
    public WorkTarget? WorkTarget { get; init; }

    public LoadTarget? LoadTarget { get; init; }

    public RestTarget? RestAfterStep { get; init; }

    public TimeConstraint? TimeConstraint { get; init; }

    public EstimatedDuration? EstimatedStepDuration { get; init; }

    public WorkIntentPrescription? IntentOverride { get; private init; }

    private List<MeasurementOverride>? measurementOverrides = [];
    public IReadOnlyList<MeasurementOverride> MeasurementOverrides =>
        measurementOverrides is { } overrides
            ? Array.AsReadOnly(overrides.OrderBy(item => item.ExerciseStepId?.Value).ThenBy(item => item.Type)
                .ThenBy(item => item.Aggregation).ToArray())
            : [];

    public WorkPartitionPrescription? Partition { get; init; }

    public LateralityExecution? SideExecution { get; init; }

    public string? Notes { get; init; }

    // EF writes null to this field when a legacy Prescription JSON document omits or nulls the collection.
    private readonly List<EquipmentConfigurationOverride>? equipmentConfigurationOverrides = [];

    public IReadOnlyList<EquipmentConfigurationOverride> EquipmentConfigurationOverrides =>
        equipmentConfigurationOverrides is { } overrides ? overrides.AsReadOnly() : [];

    private List<RepExecutionOverride> executionOverrides = [];

    public IReadOnlyList<RepExecutionOverride> ExecutionOverrides =>
        Array.AsReadOnly(executionOverrides.OrderBy(item => item.ExerciseStepId.Value).ToArray());

    internal WorkoutStepPrescription WithExecutionOverrides(IEnumerable<RepExecutionOverride> overrides) =>
        this with { executionOverrides = overrides.ToList() };

    private List<WorkoutAssistanceOverride> assistanceOverrides = [];

    public IReadOnlyList<WorkoutAssistanceOverride> AssistanceOverrides =>
        Array.AsReadOnly(assistanceOverrides.OrderBy(item => item.ExerciseStepId.Value).ToArray());

    internal WorkoutStepPrescription WithAssistanceOverrides(IEnumerable<WorkoutAssistanceOverride> overrides) =>
        this with { assistanceOverrides = overrides.ToList() };

    private WorkoutStepPrescription()
    {
        // EF Core
    }

    [System.Text.Json.Serialization.JsonConstructor]
    private WorkoutStepPrescription(
        WorkTarget? workTarget,
        LoadTarget? loadTarget,
        RestTarget? restAfterStep,
        TimeConstraint? timeConstraint,
        EstimatedDuration? estimatedStepDuration,
        WorkPartitionPrescription? partition,
        WorkIntentPrescription? intentOverride,
        LateralityExecution? sideExecution,
        string? notes,
        IReadOnlyList<EquipmentConfigurationOverride>? equipmentConfigurationOverrides = null,
        IReadOnlyList<RepExecutionOverride>? executionOverrides = null,
        IReadOnlyList<WorkoutAssistanceOverride>? assistanceOverrides = null,
        IReadOnlyList<MeasurementOverride>? measurementOverrides = null)
    {
        WorkTarget = workTarget;
        LoadTarget = loadTarget;
        RestAfterStep = restAfterStep;
        TimeConstraint = timeConstraint;
        EstimatedStepDuration = estimatedStepDuration;
        Partition = partition;
        IntentOverride = intentOverride is null ? null : WorkIntentPrescription.New(intentOverride.WorkIntent);
        this.measurementOverrides = MeasurementCollections.NormalizeOverrides((measurementOverrides ?? []).Concat(
            (intentOverride?.MeasurementTargets ?? []).Select(target => MeasurementOverride.Replace(target))));
        SideExecution = ValidateLateralityExecution(workTarget, sideExecution);
        Notes = notes;
        var overrides = equipmentConfigurationOverrides?.ToArray() ?? [];
        foreach (var configuration in overrides)
        {
            ArgumentNullException.ThrowIfNull(configuration);
        }

        if (overrides.Select(item => (item.ExerciseStepId, item.Configuration.EquipmentId)).Distinct().Count() != overrides.Length)
        {
            throw new ArgumentException("Duplicate equipment override in the same scope.", nameof(equipmentConfigurationOverrides));
        }

        this.equipmentConfigurationOverrides = overrides.ToList();

        foreach (var executionOverride in executionOverrides ?? [])
        {
            ArgumentNullException.ThrowIfNull(executionOverride);
            if (this.executionOverrides.Any(existing => existing.ExerciseStepId == executionOverride.ExerciseStepId))
            {
                throw new ArgumentException("An exercise step can have only one execution override.", nameof(executionOverrides));
            }

            this.executionOverrides.Add(new RepExecutionOverride(executionOverride.ExerciseStepId, executionOverride.ExecutionDetails));
        }

        foreach (var assistanceOverride in assistanceOverrides ?? [])
        {
            ArgumentNullException.ThrowIfNull(assistanceOverride);
            if (this.assistanceOverrides.Any(existing => existing.ExerciseStepId == assistanceOverride.ExerciseStepId))
            {
                throw new ArgumentException("An exercise step can have only one assistance override.", nameof(assistanceOverrides));
            }

            this.assistanceOverrides.Add(new WorkoutAssistanceOverride(assistanceOverride.ExerciseStepId, assistanceOverride.Configurations));
        }
    }

    public static WorkoutStepPrescription New(
        WorkTarget? workTarget = null,
        LoadTarget? loadTarget = null,
        RestTarget? restAfterStep = null,
        TimeConstraint? timeConstraint = null,
        EstimatedDuration? estimatedDuration = null,
        WorkPartitionPrescription? partition = null,
        WorkIntentPrescription? intentOverride = null,
        LateralityExecution? lateralityExecution = null,
        string? notes = null,
        IReadOnlyList<EquipmentConfigurationOverride>? equipmentConfigurationOverrides = null,
        IReadOnlyList<RepExecutionOverride>? executionOverrides = null,
        IReadOnlyList<WorkoutAssistanceOverride>? assistanceOverrides = null,
        IReadOnlyList<MeasurementOverride>? measurementOverrides = null)
    {
        return new WorkoutStepPrescription(
            workTarget,
            loadTarget,
            restAfterStep,
            timeConstraint,
            estimatedDuration,
            partition,
            intentOverride,
            lateralityExecution,
            notes,
            equipmentConfigurationOverrides,
            executionOverrides,
            assistanceOverrides,
            measurementOverrides);
    }

    public static WorkoutStepPrescription FromExercise(Exercise exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        var firstBlock = exercise.Steps.FirstOrDefault();

        return New(
            workTarget: firstBlock?.Target,
            loadTarget: firstBlock?.LoadTarget,
            restAfterStep: firstBlock?.TransitionAfterStep);
    }

    public WorkoutStepPrescription WithEstimatedDurationSeconds(int seconds)
    {
        return this with
        {
            EstimatedStepDuration = EstimatedDuration.Seconds(seconds),
        };
    }

    public WorkoutStepPrescription WithRestAfterStep(RestTarget? restAfterStep)
    {
        return this with
        {
            RestAfterStep = restAfterStep,
        };
    }

    public WorkoutStepPrescription WithLateralityExecution(
        LateralityExecution? lateralityExecution)
    {
        return this with
        {
            SideExecution = ValidateLateralityExecution(
                WorkTarget,
                lateralityExecution)
        };
    }

    public WorkoutStepPrescription AsAlternating()
    {
        return WithLateralityExecution(LateralityExecution.Alternating);
    }

    public WorkoutStepPrescription AsLeftThenRight()
    {
        return WithLateralityExecution(LateralityExecution.LeftThenRight);
    }

    public WorkoutStepPrescription AsRightThenLeft()
    {
        return WithLateralityExecution(LateralityExecution.RightThenLeft);
    }

    public WorkoutStepPrescription AsWeakSideFirst()
    {
        return WithLateralityExecution(LateralityExecution.WeakSideFirst);
    }

    public bool Equals(WorkoutStepPrescription? other) =>
        other is not null &&
        WorkTarget == other.WorkTarget &&
        LoadTarget == other.LoadTarget &&
        RestAfterStep == other.RestAfterStep &&
        TimeConstraint == other.TimeConstraint &&
        EstimatedStepDuration == other.EstimatedStepDuration &&
        IntentOverride == other.IntentOverride &&
        MeasurementOverrides.SequenceEqual(other.MeasurementOverrides) &&
        Partition == other.Partition &&
        SideExecution == other.SideExecution &&
        Notes == other.Notes &&
        EquipmentConfigurationOverrides.SequenceEqual(other.EquipmentConfigurationOverrides) &&
        ExecutionOverrides.SequenceEqual(other.ExecutionOverrides) &&
        AssistanceOverrides.SequenceEqual(other.AssistanceOverrides);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(WorkTarget);
        hash.Add(LoadTarget);
        hash.Add(RestAfterStep);
        hash.Add(TimeConstraint);
        hash.Add(EstimatedStepDuration);
        hash.Add(IntentOverride);
        foreach (var item in MeasurementOverrides) hash.Add(item);
        hash.Add(Partition);
        hash.Add(SideExecution);
        hash.Add(Notes);
        foreach (var configuration in EquipmentConfigurationOverrides)
        {
            hash.Add(configuration);
        }

        foreach (var executionOverride in ExecutionOverrides)
        {
            hash.Add(executionOverride);
        }

        foreach (var assistanceOverride in AssistanceOverrides)
        {
            hash.Add(assistanceOverride);
        }

        return hash.ToHashCode();
    }

    internal static LateralityExecution? ValidateLateralityExecution(
        WorkTarget? workTarget,
        LateralityExecution? lateralityExecution)
    {
        if (lateralityExecution is null)
        {
            return null;
        }

        ValidateLateralityExecutionValue(lateralityExecution.Value);

        if (workTarget is null)
        {
            if (lateralityExecution == LateralityExecution.NotApplicable)
            {
                return lateralityExecution;
            }

            throw new ArgumentException(
                "Laterality execution requires a work target.",
                nameof(lateralityExecution));
        }

        return workTarget.Scope switch
        {
            WorkTargetScope.Total => ValidateForTotalScope(lateralityExecution.Value),
            WorkTargetScope.PerSide => ValidateForPerSideScope(lateralityExecution.Value),
            WorkTargetScope.Left => ValidateForLeftScope(lateralityExecution.Value),
            WorkTargetScope.Right => ValidateForRightScope(lateralityExecution.Value),
            _ => throw new ArgumentOutOfRangeException(
                nameof(workTarget.Scope),
                workTarget.Scope,
                "Unsupported work target scope.")
        };
    }

    private static void ValidateLateralityExecutionValue(
        LateralityExecution lateralityExecution)
    {
        switch (lateralityExecution)
        {
            case LateralityExecution.NotApplicable:
            case LateralityExecution.Alternating:
            case LateralityExecution.LeftThenRight:
            case LateralityExecution.RightThenLeft:
            case LateralityExecution.WeakSideFirst:
            case LateralityExecution.LeftOnly:
            case LateralityExecution.RightOnly:
                return;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(lateralityExecution),
                    lateralityExecution,
                    "Unsupported laterality execution.");
        }
    }

    private static LateralityExecution ValidateForTotalScope(
        LateralityExecution lateralityExecution)
    {
        return lateralityExecution switch
        {
            LateralityExecution.NotApplicable => lateralityExecution,

            // Example: 20 total alternating lunges.
            LateralityExecution.Alternating => lateralityExecution,

            _ => throw new ArgumentException(
                $"{lateralityExecution} requires a side-specific or per-side work target.")
        };
    }

    private static LateralityExecution ValidateForPerSideScope(
        LateralityExecution lateralityExecution)
    {
        return lateralityExecution switch
        {
            LateralityExecution.Alternating => lateralityExecution,
            LateralityExecution.LeftThenRight => lateralityExecution,
            LateralityExecution.RightThenLeft => lateralityExecution,
            LateralityExecution.WeakSideFirst => lateralityExecution,

            _ => throw new ArgumentException(
                $"{lateralityExecution} is not valid for a per-side work target.")
        };
    }

    private static LateralityExecution ValidateForLeftScope(
        LateralityExecution lateralityExecution)
    {
        return lateralityExecution switch
        {
            LateralityExecution.LeftOnly => lateralityExecution,

            _ => throw new ArgumentException(
                $"{lateralityExecution} is not valid for a left-side-only work target.")
        };
    }

    private static LateralityExecution ValidateForRightScope(
        LateralityExecution lateralityExecution)
    {
        return lateralityExecution switch
        {
            LateralityExecution.RightOnly => lateralityExecution,

            _ => throw new ArgumentException(
                $"{lateralityExecution} is not valid for a right-side-only work target.")
        };
    }
}
