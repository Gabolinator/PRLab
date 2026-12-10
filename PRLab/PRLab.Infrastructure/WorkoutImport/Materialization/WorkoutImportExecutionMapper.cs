using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Policies;
using PRLab.Domain.Utilities;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

internal static class WorkoutImportExecutionMapper
{
    public static IReadOnlyList<RepExecutionOverride> Resolve(
        WorkoutStepImportDraft draft,
        Exercise exercise,
        WorkoutImportCatalogs catalogs)
    {
        if (draft.Execution is not { } execution)
        {
            return [];
        }

        var cues = execution.Cues;
        var source = draft.SourceReference is { } reference ? $"{reference}: '{draft.SourceText}'" : $"'{draft.SourceText}'";
        var requirementSources = cues.Select(cue => cue.Origin.Source)
            .Append(execution.Hold?.Origin?.Source)
            .OfType<WorkoutSemanticSource>()
            .Select(origin => $"{origin.Reference}: '{origin.Text}'")
            .Distinct()
            .ToArray();
        var context = $"{source}: execution for '{exercise.Name}'";
        if (requirementSources.Length > 0)
        {
            context += $" ({string.Join(", ", requirementSources)})";
        }

        if (cues.Any(cue => cue.Scope != WorkoutExecutionScope.Rep) ||
            execution.Pause is { Scope: not (WorkoutExecutionScope.Exercise or WorkoutExecutionScope.Rep) } ||
            execution.Hold is { Scope: not WorkoutExecutionScope.Rep })
        {
            throw WorkoutImportMaterializationException.NotImplemented(
                $"{context} uses an unsupported scope. Only execution within a repetition is supported.");
        }

        try
        {
            var step = ResolveExerciseStep(exercise, execution.TargetExerciseStepId);
            var intrinsic = step.ExecutionDetails;
            var phases = cues.OfType<WorkoutDynamicExecutionSemantic>().ToLookup(cue => cue.Phase);
            if (phases.Any(group => !Enum.IsDefined(group.Key)))
            {
                throw new ArgumentException("An unknown repetition phase was specified.");
            }

            var eccentric = ResolvePhase(phases[WorkoutExecutionPhase.Eccentric], intrinsic.Eccentric);
            var concentric = ResolvePhase(phases[WorkoutExecutionPhase.Concentric], intrinsic.Concentric);
            var stationary = cues.OfType<WorkoutStationaryExecutionSemantic>()
                .Select(cue => (cue.Intent, cue.Position, cue.DurationSeconds, cue.HasExplicitDuration))
                .ToList();
            if (execution.Pause is { } pause)
            {
                stationary.Add((RepPositionExecutionIntent.Pause,
                    pause.Position?.ToString() ?? WorkoutStationaryExecutionQualifier.DefaultPosition,
                    pause.DurationSeconds, pause.DurationSeconds.HasValue));
            }

            if (execution.Hold is { } hold)
            {
                stationary.Add((RepPositionExecutionIntent.IsometricHold, hold.Position?.ToString(),
                    hold.DurationSeconds, true));
            }

            if (stationary.Count > 0 && step.Movement is null)
            {
                throw WorkoutImportMaterializationException.MovementNotFound(
                    $"{context}: stationary execution requires loaded movement positions for '{step.MovementId}'.");
            }

            var positions = ResolveStationaryExecutions(stationary, step.Movement, intrinsic, catalogs);
            var details = RepExecutionDetails.New(eccentric, concentric, positions);
            if (details.IsEmpty())
            {
                return [];
            }

            var executionOverride = new RepExecutionOverride(step.Id, details);
            ExerciseExecutionResolver.Resolve(step, executionOverride);
            return [executionOverride];
        }
        catch (ArgumentException exception)
        {
            throw WorkoutImportMaterializationException.InvalidPrescription(
                $"{context} could not be resolved. {exception.Message}", exception);
        }
    }

    internal static ExerciseSteps ResolveExerciseStep(Exercise exercise, ExerciseStepsId? target)
    {
        var candidates = exercise.Steps.Where(step => target is null || step.Id == target).ToArray();
        return candidates is [var step]
            ? step
            : throw new ArgumentException($"Execution requirements must identify one internal exercise step on '{exercise.Name}'.");
    }

    private static RepPhaseExecutionDetails? ResolvePhase(
        IEnumerable<WorkoutDynamicExecutionSemantic> cues,
        RepPhaseExecutionDetails? intrinsic)
    {
        var requirements = cues.ToArray();
        if (requirements.Length == 0)
        {
            return null;
        }

        var intents = requirements
            .Select(cue => cue.Intent)
            .OfType<RepPhaseExecutionIntent>()
            .Distinct()
            .ToArray();
        if (intents.Length > 1 || requirements.Any(cue => cue.Intent is null && cue.DurationSeconds is null))
        {
            throw new ArgumentException("Each repetition phase requires compatible intents and durations.");
        }

        var requestedIntent = intents.Length == 0 ? (RepPhaseExecutionIntent?)null : intents[0];
        var requestedDuration = ResolveDuration(
            requirements.Select(cue => (cue.DurationSeconds, cue.HasExplicitDuration)), $"phase '{requirements[0].Phase}'");
        var inheritedDuration = requestedIntent is null || intrinsic?.Intent is null || intrinsic.Intent == requestedIntent
            ? intrinsic?.DurationSeconds
            : null;
        var effective = RepPhaseExecutionDetails.New(
            requestedIntent ?? intrinsic?.Intent,
            requestedDuration ?? inheritedDuration);
        return effective == intrinsic ? null : effective;
    }

    private static IReadOnlyList<RepPositionExecutionDetails> ResolveStationaryExecutions(
        IEnumerable<(RepPositionExecutionIntent Intent, string? Position, int? Seconds, bool Explicit)> cues,
        Movement? movement,
        RepExecutionDetails intrinsic,
        WorkoutImportCatalogs catalogs)
    {
        var replacements = new List<RepPositionExecutionDetails>();
        var groups = cues.GroupBy(cue => ResolvePosition(movement, cue.Position, cue.Intent, catalogs));
        foreach (var group in groups)
        {
            var intents = group.Select(cue => cue.Intent).Distinct().ToArray();
            if (intents is not [var intent])
            {
                throw new ArgumentException($"Conflicting execution requirements target position '{group.Key}'.");
            }

            var seconds = ResolveDuration(group.Select(cue => (cue.Seconds, cue.Explicit)), $"position '{group.Key}'");
            var existing = intrinsic.PositionExecutions.FirstOrDefault(position => position.PositionId == group.Key);
            if (existing?.Intent == intent && (seconds is null || seconds == existing.DurationSeconds))
            {
                continue;
            }

            replacements.Add(RepPositionExecutionDetails.New(group.Key, intent, seconds));
        }

        return replacements;
    }

    private static int? ResolveDuration(IEnumerable<(int? Seconds, bool Explicit)> durations, string target)
    {
        var specified = durations.Where(duration => duration.Seconds.HasValue).ToArray();
        var explicitDurations = specified.Where(duration => duration.Explicit).ToArray();
        var values = (explicitDurations.Length == 0 ? specified : explicitDurations)
            .Select(duration => duration.Seconds)
            .Distinct()
            .ToArray();
        return values.Length <= 1
            ? values.SingleOrDefault()
            : throw new ArgumentException($"Conflicting execution durations target {target}.");
    }

    internal static MovementExecutionPositionId ResolvePosition(
        Movement? movement,
        string? selector,
        RepPositionExecutionIntent intent,
        WorkoutImportCatalogs catalogs)
    {
        if (movement is null)
        {
            throw new ArgumentException("Stationary execution requires loaded movement positions.");
        }

        if (string.IsNullOrWhiteSpace(selector))
        {
            throw new ArgumentException($"The source does not specify a position for {intent} on '{movement.Name}'.");
        }

        var key = FormatingUtilities.NormalizeNameKey(selector);
        if (WorkoutStationaryExecutionQualifier.SelectsDefaultPosition(selector))
        {
            if (intent != RepPositionExecutionIntent.Pause || movement.DefaultPausePosition is not { SupportsPause: true } defaultPosition)
            {
                throw new ArgumentException($"'{movement.Name}' has no valid default position for {intent}.");
            }

            return defaultPosition.Id;
        }

        if (catalogs.ExecutionPositions.TryGetValue((movement.Id, key), out var mapped))
        {
            return ValidatePosition(movement, mapped, intent);
        }

        var matches = movement.ExecutionPositions.Where(position => position.NameKey == key).ToArray();
        return matches is [var position]
            ? ValidatePosition(movement, position.Id, intent)
            : throw new ArgumentException($"Position '{selector}' does not identify a unique position on '{movement.Name}'.");
    }

    private static MovementExecutionPositionId ValidatePosition(
        Movement movement,
        MovementExecutionPositionId id,
        RepPositionExecutionIntent intent)
    {
        var position = movement.GetExecutionPosition(id) ??
            throw new ArgumentException($"Position '{id}' does not belong to '{movement.Name}'.");
        var supported = intent switch
        {
            RepPositionExecutionIntent.Pause => position.SupportsPause,
            RepPositionExecutionIntent.IsometricHold => position.SupportsIsometricHold,
            _ => false
        };
        return supported
            ? id
            : throw new ArgumentException($"Position '{position.Name}' on '{movement.Name}' does not support {intent}.");
    }
}
