using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Policies;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Domain.Model.Value;

public sealed record ExerciseSteps
{
    public ExerciseStepsId Id { get; init; }

    public ExerciseId ExerciseId { get; private set; }

    public MovementId MovementId { get; private set; }

    public Movement Movement { get; private set; } = null!;

    public int Sequence { get; private set; }

    public WorkTarget Target { get; private set; } = null!;
    private List<MeasurementTarget>? measurementTargets = [];
    public IReadOnlyList<MeasurementTarget> MeasurementTargets => measurementTargets is { } targets ? targets.AsReadOnly() : [];
    public bool MeasurementTargetsSpecified { get; private set; }
    public LateralityExecution? SideExecution { get; private set; }
    public bool SideExecutionSpecified { get; private set; }

    public LoadTarget LoadTarget { get; private set; } = null!;

    public RestTarget RestBetweenReps { get; private set; } = null!;

    public RestTarget TransitionAfterStep { get; private set; } = null!;

    public RepExecutionDetails ExecutionDetails { get; private set; } = null!;

    private readonly List<EquipmentConfiguration>
        equipmentConfigurations = [];

    public IReadOnlyCollection<EquipmentConfiguration>
        EquipmentConfigurations =>
        equipmentConfigurations.AsReadOnly();

    public bool EquipmentConfigurationsSpecified { get; private set; }

    private readonly List<AssistanceConfiguration> assistanceConfigurations = [];

    public IReadOnlyList<AssistanceConfiguration> AssistanceConfigurations =>
        Array.AsReadOnly(AssistanceConfiguration.Order(assistanceConfigurations).ToArray());

    public bool AssistanceConfigurationsSpecified { get; private set; }

    private ExerciseSteps()
    {
        // EF Core
    }

    private ExerciseSteps(
        ExerciseStepsId id,
        ExerciseId exerciseId,
        MovementId movementId,
        int sequence,
        WorkTarget target,
        LoadTarget loadTarget,
        RestTarget restBetweenReps,
        RestTarget transitionAfterStep,
        RepExecutionDetails executionDetails,
        IReadOnlyCollection<EquipmentConfiguration>? configurations)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(loadTarget);
        ArgumentNullException.ThrowIfNull(restBetweenReps);
        ArgumentNullException.ThrowIfNull(transitionAfterStep);
        ArgumentNullException.ThrowIfNull(executionDetails);
        DomainGuard.NotEmptyId(id, nameof(id));
        DomainGuard.NotEmptyId(exerciseId, nameof(exerciseId));
        DomainGuard.NotEmptyId(movementId, nameof(movementId));

        Id = id;
        ExerciseId = exerciseId;
        MovementId = movementId;
        Sequence = ValidateSequence(sequence);
        Target = target;
        LoadTarget = loadTarget;
        RestBetweenReps = restBetweenReps;
        TransitionAfterStep = transitionAfterStep;
        ExecutionDetails = executionDetails;

        if (configurations is not null)
        {
            ReplaceEquipmentConfigurations(configurations);
        }
    }


    public static ExerciseSteps New(
        ExerciseId exerciseId,
        MovementId movementId,
        int sequence,
        WorkTarget target,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null,
        ExerciseStepsId? id = null,
        Movement? movement = null,
        IReadOnlyCollection<AssistanceConfiguration>? assistanceConfigurations = null,
        LateralityExecution? sideExecution = null,
        bool sideExecutionSpecified = false,
        IReadOnlyList<MeasurementTarget>? measurementTargets = null,
        bool measurementTargetsSpecified = false)
    {
        executionDetails?.ValidateForMovement(movementId, movement);
        ArgumentNullException.ThrowIfNull(target);

        var step = new ExerciseSteps(
            id ?? ExerciseStepsId.New(),
            exerciseId,
            movementId,
            sequence,
            target,
            loadTarget ?? LoadTarget.None(),
            restBetweenReps ?? RestTarget.None(),
            transitionAfterStep ?? RestTarget.None(),
            executionDetails?.Copy() ?? RepExecutionDetails.Empty(),
            equipmentConfigurations);

        step.SideExecution = ExerciseLateralityResolver.Validate(target, sideExecution, movementId, movement);
        step.SideExecutionSpecified = sideExecutionSpecified || sideExecution.HasValue;
        step.measurementTargets = MeasurementCollections.Normalize(measurementTargets);
        step.MeasurementTargetsSpecified = measurementTargetsSpecified || measurementTargets is not null;

        if (assistanceConfigurations is not null)
        {
            step.ReplaceAssistanceConfigurations(assistanceConfigurations);
            if (movement is not null)
            {
                Policies.ExerciseAssistanceResolver.ValidateExerciseStep(step, movement);
            }
        }

        return step;
    }

    internal void ReplaceAssistanceConfigurations(IReadOnlyCollection<AssistanceConfiguration> configurations)
    {
        var replacements = AssistanceConfiguration.CopyConfigurations(configurations);
        if (!AssistanceConfigurations.SequenceEqual(replacements))
        {
            assistanceConfigurations.Clear();
            assistanceConfigurations.AddRange(replacements);
        }

        AssistanceConfigurationsSpecified = true;
    }


    public void ChangeTarget(WorkTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        ExerciseLateralityResolver.ValidateScope(target, SideExecution);
        Target = target;
    }

    public void ChangeSideExecution(LateralityExecution? sideExecution, Movement? movement = null)
    {
        SideExecution = ExerciseLateralityResolver.Validate(Target, sideExecution, MovementId, movement ?? Movement);
        SideExecutionSpecified = true;
    }

    public void ChangeMeasurementTargets(IReadOnlyList<MeasurementTarget> targets)
    {
        measurementTargets = MeasurementCollections.Normalize(targets);
        MeasurementTargetsSpecified = true;
    }

    internal void ReplaceMovementTargetAndSideExecution(ExerciseSteps replacement)
    {
        ChangeMovement(replacement.MovementId);
        Target = replacement.Target;
        SideExecution = replacement.SideExecution;
        SideExecutionSpecified = replacement.SideExecutionSpecified;
    }

    private void ChangeMovement(MovementId movementId)
    {
        DomainGuard.NotEmptyId(movementId, nameof(movementId));
        if (MovementId == movementId)
        {
            return;
        }

        MovementId = movementId;
        Movement = null!;
    }

    public void AddEquipmentConfiguration(EquipmentConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (equipmentConfigurations.Any(existing => existing.EquipmentId == configuration.EquipmentId))
        {
            throw new ArgumentException($"Duplicate equipment configuration for '{configuration.EquipmentId}'.", nameof(configuration));
        }

        equipmentConfigurations.Add(configuration);
    }

    public bool RemoveEquipmentConfiguration(EquipmentId equipmentId) =>
        equipmentConfigurations.RemoveAll(configuration => configuration.EquipmentId == equipmentId) > 0;

    public bool ChangeEquipmentConfiguration(
        EquipmentConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var index = equipmentConfigurations.FindIndex(existing =>
            existing.EquipmentId == configuration.EquipmentId);

        if (index < 0)
        {
            return false;
        }

        if (equipmentConfigurations[index] == configuration)
        {
            return false;
        }

        equipmentConfigurations[index] = configuration;

        return true;
    }

    public void ReplaceEquipmentConfigurations(
        IReadOnlyCollection<EquipmentConfiguration> configurations)
    {
        ArgumentNullException.ThrowIfNull(configurations);

        var replacements = configurations.ToList();

        var equipmentIds = new HashSet<EquipmentId>();

        foreach (var configuration in replacements)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            if (!equipmentIds.Add(configuration.EquipmentId))
            {
                throw new ArgumentException(
                    $"Duplicate equipment configuration for '{configuration.EquipmentId}'.",
                    nameof(configurations));
            }
        }

        equipmentConfigurations.Clear();
        equipmentConfigurations.AddRange(replacements);
        EquipmentConfigurationsSpecified = true;
    }

    public void ChangeLoadTarget(LoadTarget loadTarget)
    {
        ArgumentNullException.ThrowIfNull(loadTarget);

        LoadTarget = loadTarget;
    }

    public void RemoveLoadTarget()
    {
        LoadTarget = LoadTarget.None();
    }

    public void ChangeRestBetweenReps(RestTarget restBetweenReps)
    {
        ArgumentNullException.ThrowIfNull(restBetweenReps);

        RestBetweenReps = restBetweenReps;
    }

    public void RemoveRestBetweenReps()
    {
        RestBetweenReps = RestTarget.None();
    }

    public void ChangeTransitionAfterStep(RestTarget transitionAfterStep)
    {
        ArgumentNullException.ThrowIfNull(transitionAfterStep);

        TransitionAfterStep = transitionAfterStep;
    }

    public void RemoveTransitionAfterStep()
    {
        TransitionAfterStep = RestTarget.None();
    }

    public void ChangeExecutionDetails(RepExecutionDetails executionDetails, Movement? movement = null)
    {
        ArgumentNullException.ThrowIfNull(executionDetails);

        executionDetails.ValidateForMovement(MovementId, movement ?? Movement);
        if (ExecutionDetails != executionDetails)
        {
            ExecutionDetails = executionDetails.Copy();
        }
    }

    public void RemoveExecutionDetails()
    {
        ExecutionDetails = RepExecutionDetails.Empty();
    }

    public void ChangeSequence(int sequence)
    {
        Sequence = ValidateSequence(sequence);
    }

    private static int ValidateSequence(int sequence)
    {
        if (sequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.");
        }

        return sequence;
    }
}
