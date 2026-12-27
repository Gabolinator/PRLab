using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Exercise
{
    public bool HasTechnique(MovementTechnique technique) =>
        steps.Count > 0 && steps.All(step => step.Movement?.Technique == technique);

    private void ReplaceSteps(
        IReadOnlyCollection<ExerciseStepUpdate> updatedSteps,
        Func<MovementId, Movement?>? resolveMovement)
    {
        if (updatedSteps.Count == 0)
        {
            throw new ArgumentException("An exercise must contain at least one step.", nameof(updatedSteps));
        }

        if (updatedSteps.Any(step => step is null) ||
            updatedSteps.Select(step => step.Sequence).Distinct().Count() != updatedSteps.Count)
        {
            throw new ArgumentException("Exercise steps must be present and have unique sequences.", nameof(updatedSteps));
        }

        var available = steps.ToDictionary(step => step.Id);
        var replacements = new List<(ExerciseSteps? Existing, ExerciseSteps Replacement, Movement? Movement, ExerciseStepUpdate Update)>();
        var explicitIds = updatedSteps.Select(step => step.Id).OfType<ExerciseStepsId>().ToHashSet();
        foreach (var update in updatedSteps.OrderBy(step => step.Sequence))
        {
            var existing = update.Id is { } id
                ? available.GetValueOrDefault(id) ?? throw new ArgumentException($"Exercise step '{id}' is not available.")
                : FindMatchingStep(update, available.Values, explicitIds);
            if (existing is not null)
            {
                available.Remove(existing.Id);
            }

            var updatesExecution = update.WasExecutionDetailsProvided || update.ExecutionDetails is not null;
            var execution = updatesExecution ? update.ExecutionDetails : existing?.ExecutionDetails;
            var assistance = update.AssistanceConfigurations ?? existing?.AssistanceConfigurations;
            var updatesSideExecution = update.WasSideExecutionProvided || update.SideExecution.HasValue;
            var sideExecution = updatesSideExecution ? update.SideExecution : existing?.SideExecution;
            var movement = resolveMovement?.Invoke(update.MovementId) ??
                (existing?.MovementId == update.MovementId ? existing.Movement : null);
            var replacement = ExerciseSteps.New(
                Id,
                update.MovementId,
                update.Sequence,
                update.Target,
                update.LoadTarget,
                update.RestBetweenReps,
                update.TransitionAfterStep,
                execution,
                update.EquipmentConfigurations ?? existing?.EquipmentConfigurations,
                movement: movement,
                assistanceConfigurations: assistance,
                sideExecution: sideExecution,
                sideExecutionSpecified: updatesSideExecution || existing?.SideExecutionSpecified == true,
                measurementTargets: update.MeasurementTargets ?? existing?.MeasurementTargets,
                measurementTargetsSpecified: update.MeasurementTargets is not null || existing?.MeasurementTargetsSpecified == true);
            replacements.Add((existing, replacement, movement, update));
        }

        steps.RemoveAll(step => available.ContainsKey(step.Id));
        foreach (var (existing, replacement, movement, update) in replacements)
        {
            if (existing is null)
            {
                steps.Add(replacement);
                continue;
            }

            existing.ReplaceMovementTargetAndSideExecution(replacement);
            existing.ChangeSequence(replacement.Sequence);
            existing.ChangeLoadTarget(replacement.LoadTarget);
            existing.ChangeRestBetweenReps(replacement.RestBetweenReps);
            existing.ChangeTransitionAfterStep(replacement.TransitionAfterStep);
            if (update.MeasurementTargets is not null)
            {
                existing.ChangeMeasurementTargets(replacement.MeasurementTargets);
            }
            if (update.WasExecutionDetailsProvided || update.ExecutionDetails is not null)
            {
                existing.ChangeExecutionDetails(replacement.ExecutionDetails, movement);
            }
            if (update.EquipmentConfigurations is not null)
            {
                existing.ReplaceEquipmentConfigurations(replacement.EquipmentConfigurations);
            }
            if (update.AssistanceConfigurations is not null)
            {
                existing.ReplaceAssistanceConfigurations(replacement.AssistanceConfigurations);
            }
        }

        ResequenceSteps();
    }

    private static ExerciseSteps? FindMatchingStep(
        ExerciseStepUpdate update,
        IEnumerable<ExerciseSteps> available,
        HashSet<ExerciseStepsId> explicitIds)
    {
        var candidates = available
            .Where(step => step.MovementId == update.MovementId && !explicitIds.Contains(step.Id))
            .ToArray();
        return candidates.FirstOrDefault(step => step.Sequence == update.Sequence)
            ?? (candidates.Length == 1 ? candidates[0] : null);
    }

    public void AddStep(
        ExerciseSteps steps,
        User? changedBy = null,
        int? atSequence = null)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (steps.ExerciseId != Id || this.steps.Any(step => step.Id == steps.Id))
        {
            throw new ArgumentException("The step must belong to the exercise and have a unique identity.", nameof(steps));
        }

        var targetSequence = NormalizeInsertSequence(atSequence ?? steps.Sequence);

        ShiftStepsFromSequence(targetSequence);

        steps.ChangeSequence(targetSequence);

        this.steps.Add(steps);

        MarkUpdated(changedBy);
    }

    public void AddStep(
        MovementId movementId,
        WorkTarget target,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        User? changedBy = null,
        int? atSequence = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null,
        Movement? movement = null,
        IReadOnlyCollection<AssistanceConfiguration>? assistanceConfigurations = null,
        LateralityExecution? sideExecution = null,
        IReadOnlyList<MeasurementTarget>? measurementTargets = null)
    {
        ArgumentNullException.ThrowIfNull(target);

        var Step = ExerciseSteps.New(
            exerciseId: Id,
            movementId: movementId,
            sequence: GetNextSequence(),
            target: target,
            loadTarget: loadTarget,
            restBetweenReps: restBetweenReps,
            transitionAfterStep: transitionAfterStep,
            executionDetails: executionDetails,
            equipmentConfigurations: equipmentConfigurations,
            movement: movement,
            sideExecution: sideExecution,
            measurementTargets: measurementTargets,
            assistanceConfigurations: assistanceConfigurations
        );

        AddStep(
            Step,
            changedBy,
            atSequence);
    }

    public void AddStep(
        MovementId movementId,
        decimal value,
        WorkTargetType targetType,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        User? changedBy = null,
        int? atSequence = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null,
        Movement? movement = null,
        IReadOnlyCollection<AssistanceConfiguration>? assistanceConfigurations = null,
        LateralityExecution? sideExecution = null,
        IReadOnlyList<MeasurementTarget>? measurementTargets = null)
    {
        AddStep(
            movementId: movementId,
            target: WorkTarget.New(value, targetType),
            loadTarget: loadTarget,
            restBetweenReps: restBetweenReps,
            transitionAfterStep: transitionAfterStep,
            executionDetails: executionDetails,
            equipmentConfigurations: equipmentConfigurations,
            movement: movement,
            changedBy: changedBy,
            atSequence: atSequence,
            sideExecution: sideExecution,
            measurementTargets: measurementTargets,
            assistanceConfigurations: assistanceConfigurations);
    }
    
    public void RemoveStep(ExerciseStepsId exerciseStepsId, User? changedBy = null)
    {
        var Step = steps
            .FirstOrDefault(existingStep => existingStep.Id == exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        if (steps.Count == 1)
        {
            throw new InvalidOperationException("An exercise must contain at least one step.");
        }

        steps.Remove(Step);
        ResequenceSteps();
        MarkUpdated(changedBy);
    }

    public void MoveStep(
        ExerciseStepsId exerciseStepsId,
        int newSequence,
        User? changedBy = null)
    {
        if (newSequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.");
        }

        var orderedSteps = steps.OrderBy(step => step.Sequence).ToList();
        var step = orderedSteps.FirstOrDefault(step => step.Id == exerciseStepsId);
        if (step is null)
        {
            return;
        }

        orderedSteps.Remove(step);
        var targetIndex = Math.Min(newSequence - 1, orderedSteps.Count);
        orderedSteps.Insert(targetIndex, step);
        ResequenceSteps(orderedSteps);

        MarkUpdated(changedBy);
    }

    public void ChangeStepTarget(
        ExerciseStepsId exerciseStepsId,
        decimal value,
        WorkTargetType targetType,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeTarget(WorkTarget.New(value, targetType));

        MarkUpdated(changedBy);
    }

    public void ChangeStepLoadTarget(
        int sequence,
        LoadTarget loadTarget,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(sequence);

        if (Step is null)
        {
            return;
        }

        Step.ChangeLoadTarget(loadTarget);

        MarkUpdated(changedBy);
    }
    
    public void ChangeStepLoadTarget(
        ExerciseStepsId exerciseStepsId,
        LoadTarget loadTarget,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeLoadTarget(loadTarget);

        MarkUpdated(changedBy);
    }

    public void RemoveStepLoadTarget(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveLoadTarget();

        MarkUpdated(changedBy);
    }

    public void ChangeStepRestBetweenReps(
        ExerciseStepsId exerciseStepsId,
        RestTarget restBetweenReps,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeRestBetweenReps(restBetweenReps);

        MarkUpdated(changedBy);
    }

    public void RemoveStepRestBetweenReps(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveRestBetweenReps();

        MarkUpdated(changedBy);
    }

    public void ChangeStepTransitionAfterStep(
        ExerciseStepsId exerciseStepsId,
        RestTarget transitionAfterStep,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeTransitionAfterStep(transitionAfterStep);

        MarkUpdated(changedBy);
    }

    public void RemoveStepTransitionAfterStep(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveTransitionAfterStep();

        MarkUpdated(changedBy);
    }

    public void ChangeStepExecutionDetails(
        ExerciseStepsId exerciseStepsId,
        RepExecutionDetails executionDetails,
        User? changedBy = null,
        Movement? movement = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeExecutionDetails(executionDetails, movement);

        MarkUpdated(changedBy);
    }

    public void RemoveStepExecutionDetails(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveExecutionDetails();

        MarkUpdated(changedBy);
    }

    private ExerciseSteps? GetStepOrDefault(ExerciseStepsId exerciseStepsId)
    {
        return steps
            .FirstOrDefault(Step => Step.Id == exerciseStepsId);
    }

    private ExerciseSteps? GetStepOrDefault(int exerciseStepSequence)
    {
        return steps
            .FirstOrDefault(Step => Step.Sequence == exerciseStepSequence);
    }

    
    private int GetNextSequence()
    {
        if (steps.Count == 0)
        {
            return 1;
        }

        return steps.Max(Step => Step.Sequence) + 1;
    }
    
    private int NormalizeInsertSequence(int? atSequence)
    {
        var nextSequence = GetNextSequence();

        if (atSequence is null)
        {
            return nextSequence;
        }

        if (atSequence <= 0)
        {
            throw new ArgumentException(
                "Step sequence must be greater than zero.",
                nameof(atSequence));
        }

        if (atSequence > steps.Count)
        {
            return nextSequence;
        }

        return atSequence.Value;
    }

    private void ShiftStepsFromSequence(int sequence)
    {
        foreach (var Step in steps
                     .Where(existingStep => existingStep.Sequence >= sequence)
                     .OrderByDescending(existingStep => existingStep.Sequence))
        {
            Step.ChangeSequence(Step.Sequence + 1);
        }
    }

    private void ResequenceSteps() => ResequenceSteps(steps.OrderBy(step => step.Sequence).ToList());

    private static void ResequenceSteps(IReadOnlyList<ExerciseSteps> orderedSteps)
    {
        for (var index = 0; index < orderedSteps.Count; index++)
        {
            orderedSteps[index].ChangeSequence(index + 1);
        }
    }
}
