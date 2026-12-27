using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Domain.Model.Value.WorkoutValue;

public sealed record WorkoutBlockSegmentStep
{
    private WorkoutStepPrescription? prescription;
    private List<RepExecutionOverride> executionOverrides = [];
    private List<WorkoutAssistanceOverride> assistanceOverrides = [];

    public WorkoutBlockSegmentStepId Id { get; init; }

    public WorkoutBlockSegmentId SegmentId { get; init; }

    private ExerciseId? exerciseId;
    public ExerciseId? ExerciseId { get => exerciseId; init => exerciseId = value; }

    private Exercise? exercise;
    public Exercise? Exercise { get => exercise; init => exercise = value; }

    private WorkoutStepKind stepKind;
    public WorkoutStepKind StepKind { get => stepKind; init => stepKind = value; }

    public WorkoutStepPrescription? Prescription
    {
        get
        {
            var result = executionOverrides.Count == 0 ? prescription : prescription?.WithExecutionOverrides(executionOverrides);
            return assistanceOverrides.Count == 0 ? result : result?.WithAssistanceOverrides(assistanceOverrides);
        }
        init => SetPrescription(value);
    }

    private int sequence;
    public int Sequence { get => sequence; init => sequence = value; }

    private RestTarget? rest;
    public RestTarget? Rest { get => rest; init => rest = value; }

    private string? notes;
    public string? Notes { get => notes; init => notes = value; }

    private void SetPrescription(WorkoutStepPrescription? value)
    {
        executionOverrides = value?.ExecutionOverrides.ToList() ?? [];
        assistanceOverrides = value?.AssistanceOverrides.ToList() ?? [];
        prescription = executionOverrides.Count == 0 ? value : value?.WithExecutionOverrides([]);
        if (assistanceOverrides.Count > 0)
        {
            prescription = prescription?.WithAssistanceOverrides([]);
        }
    }

    internal void ChangeSequence(int newSequence)
    {
        ValidateSequenceOrThrow(newSequence);
        sequence = newSequence;
    }

    internal void ApplyContent(WorkoutBlockSegmentStep replacement)
    {
        if (replacement.Id != Id || replacement.SegmentId != SegmentId)
        {
            throw new ArgumentException("Step replacement must retain its identity and parent.", nameof(replacement));
        }

        exerciseId = replacement.ExerciseId;
        exercise = replacement.Exercise;
        stepKind = replacement.StepKind;
        if (Prescription != replacement.Prescription)
        {
            SetPrescription(replacement.Prescription);
        }
        if (rest != replacement.Rest)
        {
            rest = replacement.Rest;
        }
        notes = replacement.Notes;
        ChangeSequence(replacement.Sequence);
        ValidateOrThrow();
    }

    private WorkoutBlockSegmentStep()
    {
        // EF Core
    }

    private WorkoutBlockSegmentStep(
        WorkoutBlockSegmentStepId id,
        WorkoutBlockSegmentId segmentId,
        ExerciseId? exerciseId,
        Exercise? exercise,
        WorkoutStepKind stepKind,
        WorkoutStepPrescription? prescription,
        int sequence,
        RestTarget? rest,
        string? notes)
    {
        if (stepKind == WorkoutStepKind.Rest && (rest is null || rest.IsEmpty()))
        {
            throw new ArgumentException("Workout Rest block must have RestTarget");
        }
        
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Workout block segment step id cannot be empty.", nameof(id));
        }

        if (segmentId.Value == Guid.Empty)
        {
            throw new ArgumentException("Workout block segment id cannot be empty.", nameof(segmentId));
        }

        ValidateSequenceOrThrow(sequence);

        Id = id;
        SegmentId = segmentId;
        ExerciseId = exerciseId;
        Exercise = exercise;
        StepKind = stepKind;
        Prescription = prescription;
        Sequence = sequence;
        Rest = rest;
        Notes = notes;

        ValidateOrThrow();
    }
    
    

    public static WorkoutBlockSegmentStep NewExerciseStep(
        WorkoutBlockSegmentId segmentId,
        Exercise exercise,
        int sequence,
        WorkoutStepPrescription? prescription = null,
        string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        PRLab.Domain.Policies.ExerciseLateralityResolver.ValidatePrescription(exercise, prescription);
        PRLab.Domain.Policies.MeasurementTargetResolver.Validate(exercise, prescription);
        if (prescription?.EquipmentConfigurationOverrides.Count > 0)
        {
            PRLab.Domain.Policies.ExerciseEquipmentResolver.Resolve(exercise, prescription.EquipmentConfigurationOverrides);
        }

        if (prescription?.ExecutionOverrides.Count > 0)
        {
            PRLab.Domain.Policies.ExerciseExecutionResolver.Validate(exercise, prescription.ExecutionOverrides);
        }

        PRLab.Domain.Policies.ExerciseAssistanceResolver.Resolve(
            exercise, prescription?.AssistanceOverrides, prescription?.EquipmentConfigurationOverrides);
    
        return new WorkoutBlockSegmentStep(
            WorkoutBlockSegmentStepId.New(),
            segmentId,
            exercise.Id,
            exercise,
            WorkoutStepKind.Exercise,
            prescription ?? WorkoutStepPrescription.FromExercise(exercise),
            sequence,
            null,
            notes ?? prescription?.Notes);
    }

    public static WorkoutBlockSegmentStep NewExerciseStep(
        WorkoutBlockSegmentId segmentId,
        ExerciseId exerciseId,
        int sequence,
        WorkoutStepPrescription? prescription = null,
        string? notes = null)
    {
        return new WorkoutBlockSegmentStep(
            id: WorkoutBlockSegmentStepId.New(),
            segmentId: segmentId,
            stepKind: WorkoutStepKind.Exercise,
            sequence: sequence,
            exerciseId: exerciseId,
            exercise: null,
            prescription: prescription,
            rest: null,
            notes: notes);
    }
    
    public static WorkoutBlockSegmentStep NewRestStep(
        WorkoutBlockSegmentId segmentId,
        RestTarget rest,
        int sequence,
        string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(rest);

        return new WorkoutBlockSegmentStep(
            WorkoutBlockSegmentStepId.New(),
            segmentId,
            null,
            null,
            WorkoutStepKind.Rest,
            null,
            sequence,
            rest,
            notes);
    }

    public static WorkoutBlockSegmentStep NewInstructionStep(
        WorkoutBlockSegmentId segmentId,
        string notes,
        int sequence)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            throw new ArgumentException("Instruction step notes cannot be empty.", nameof(notes));
        }

        return new WorkoutBlockSegmentStep(
            WorkoutBlockSegmentStepId.New(),
            segmentId,
            null,
            null,
            WorkoutStepKind.Instruction,
            null,
            sequence,
            null,
            notes);
    }

    public bool IsValid()
    {
        if (StepKind == WorkoutStepKind.Rest && Rest is null)
        {
            return false;
        }

        if (StepKind == WorkoutStepKind.Exercise && ExerciseId is null)
        {
            return false;
        }

        if (StepKind == WorkoutStepKind.Exercise && Prescription is null)
        {
            return false;
        }

        if (StepKind == WorkoutStepKind.Instruction && string.IsNullOrWhiteSpace(Notes))
        {
            return false;
        }

        return true;
    }
    
    public WorkoutBlockSegmentStep WithRestAfterStep(RestTarget? restAfterStep)
    {
        var prescription = Prescription ?? WorkoutStepPrescription.New();

        return this with
        {
            Prescription = prescription.WithRestAfterStep(restAfterStep)
        };
    }
    
    public WorkoutBlockSegmentStep WithSequence(int sequence)
    {
       ValidateSequenceOrThrow(sequence);
       return this with
       {
           Sequence = sequence,
       };
    }

    public WorkoutBlockSegmentStep ApplyDefaultRestAfterStep(RestTarget? defaultRestAfterStep)
    {
        if (StepKind != WorkoutStepKind.Exercise)
        {
            return this;
        }

        if (defaultRestAfterStep is null)
        {
            return this;
        }

        if (Prescription?.RestAfterStep is not null)
        {
            return this;
        }

        return WithRestAfterStep(defaultRestAfterStep);
    }
    
    private void ValidateOrThrow()
    {
        if (!IsValid())
        {
            throw new InvalidOperationException("Workout block segment step is invalid.");
        }
    }
    
    private static void ValidateSequenceOrThrow(int sequence)
    {
        if (sequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.", nameof(sequence));
        }
    }
}
