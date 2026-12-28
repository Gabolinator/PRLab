using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Policies;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Ownership;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Formatting.Formatters.Shared;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

public sealed class WorkoutImportMaterializer(
    IAppLogger logger)
    : IWorkoutImportMaterializer
{
    public Task<WorkoutImportMaterializationResult> MaterializeAsync(
        WorkoutImportDraft draft,
        User user,
        WorkoutImportCatalogs catalogs,
        ImportProvenance provenance,
        CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(draft);
            ArgumentNullException.ThrowIfNull(user);
            ArgumentNullException.ThrowIfNull(provenance);

            ct.ThrowIfCancellationRequested();

            var severeWarnings =
                draft.Warnings
                    .Where(warning =>
                        warning.Severity == WorkoutImportIssueSeverity.Error)
                    .Select(warning => new WorkoutImportMaterializationIssue(
                        WorkoutImportMaterializationIssueCode.InvalidDraft,
                        WorkoutImportMaterializationSeverity.Error,
                        warning.Message))
                    .ToList();

            if (severeWarnings.Count > 0)
            {
                return Task.FromResult(WorkoutImportMaterializationResult.Failed(severeWarnings));
            }

            LogMaterializationPlan(draft, catalogs);

            var blockFactory =
                new WorkoutImportBlockFactory(catalogs);

            try
            {
                var blocks = CreateWorkoutBlocks(draft, user, blockFactory, ct, logger);
                LogMaterializedBlocks(blocks);

                var workoutProvenance = provenance.WithSourceItem(
                    draft.SourceItemIdentifier,
                    draft.ContentFingerprint,
                    draft.SourceItemDate);

                var workout = CreateWorkoutAggregate(
                    draft,
                    user,
                    blocks,
                    workoutProvenance,
                    null);
                return Task.FromResult(WorkoutImportMaterializationResult.Success(workout, blockFactory.Warnings));
            }
            catch (WorkoutImportMaterializationException exception)
            {
                var issue = new WorkoutImportMaterializationIssue(
                    exception.Code,
                    WorkoutImportMaterializationSeverity.Error,
                    exception.Message);

                return Task.FromResult(WorkoutImportMaterializationResult.Failed([issue, .. blockFactory.Warnings]));
            }
            catch (NotImplementedException exception)
            {
                var issue = new WorkoutImportMaterializationIssue(
                    WorkoutImportMaterializationIssueCode.NotImplemented,
                    WorkoutImportMaterializationSeverity.Error,
                    exception.Message);

                return Task.FromResult(WorkoutImportMaterializationResult.Failed([issue, .. blockFactory.Warnings]));
            }
        }
        catch (Exception exception)
        {
            return Task.FromException<WorkoutImportMaterializationResult>(exception);
        }
    }

    internal static IReadOnlyList<WorkoutBlock> CreateWorkoutBlocks(
        WorkoutImportDraft draft,
        User user,
        WorkoutImportBlockFactory blockFactory,
        CancellationToken ct,
        IAppLogger? logger = null)
    {
        var blocks = new List<WorkoutBlock>();
        var pendingRows = new List<WorkoutImportRowDraft>();

        var remainingBlockDrafts = draft.Blocks.ToList();

        foreach (var row in draft.Rows)
        {
            ct.ThrowIfCancellationRequested();

            ValidateRowEquipmentAssignment(row);
            ValidateTimeCapScheduling(row);

            var matchingBlocks =
                remainingBlockDrafts
                    .Where(block => block.IsFromRow(row))
                    .ToList();

            if (matchingBlocks.Count == 0)
            {
                pendingRows.Add(row);
                continue;
            }

            var hasIntervalBlock = matchingBlocks.Any(block =>
                block.Segments.Any(segment => segment.WorkMode == WorkMode.Intervals));
            if (hasIntervalBlock &&
                (matchingBlocks.Count > 1 || draft.Rows.Count(matchingBlocks[0].IsFromRow) > 1))
            {
                throw WorkoutImportMaterializationException.InvalidBlock(
                    $"Interval scheduling for row '{row.SourceReference}' requires an unambiguous block association.");
            }

            if (!hasIntervalBlock && row.Steps.Any(step => step.Cadence?.HasFixedIntervalInformation == true))
            {
                throw WorkoutImportMaterializationException.InvalidSegment(
                    $"Fixed interval scheduling for row '{row.SourceReference}' conflicts with its associated block.");
            }

            FlushPendingRows(
                blocks,
                pendingRows,
                user,
                blockFactory);

            foreach (var blockDraft in matchingBlocks)
            {
                var block = blockFactory.CreateFromBlockDraft(
                    blockDraft,
                    user);

                blocks.Add(block);

                remainingBlockDrafts.Remove(blockDraft);
                foreach (var segment in block.Segments)
                {
                    if (segment.IntervalPrescription is { } interval)
                    {
                        logger?.Log(
                            nameof(WorkoutImportMaterializer),
                            $"Materialized segment '{segment.Name}' · {segment.WorkMode} · Every {interval.Duration.TotalSeconds} s · " +
                            $"{interval.Scope} · Starts on clock: {interval.StartsOnClock} · Repeats: {block.BlockRepeatPrescription.RepeatCount} · " +
                            $"Score type: {segment.ScoreType} · Materialized steps: {segment.Steps.Count}");
                    }
                }
            }
        }

        FlushPendingRows(
            blocks,
            pendingRows,
            user,
            blockFactory);

        if (remainingBlockDrafts.Count > 0)
        {
            throw WorkoutImportMaterializationException.InvalidBlock(
                $"{remainingBlockDrafts.Count} explicit workout block " +
                "drafts could not be associated with their source rows.");
        }

        return blocks;
    }

    private static void ValidateRowEquipmentAssignment(WorkoutImportRowDraft row)
    {
        var equipment = row.RowSemanticItems.OfType<WorkoutEquipmentSemantic>().FirstOrDefault();
        if (equipment is not null)
        {
            throw WorkoutImportMaterializationException.NotImplemented(
                $"Row '{row.SourceReference}' has equipment '{equipment.Name}' with no resolved exercise assignment.");
        }
    }

    private static void ValidateTimeCapScheduling(WorkoutImportRowDraft row)
    {
        var timeCap = row.RowSemanticItems.OfType<WorkoutTimeCapSemantic>().FirstOrDefault();
        if (timeCap is not null)
        {
            throw WorkoutImportMaterializationException.NotImplemented(
                $"Row '{row.SourceReference}' has a {timeCap.Seconds}-second time cap that requires segment scheduling.");
        }
    }

    private static Workout CreateWorkoutAggregate(
        WorkoutImportDraft draft,
        User user,
        IReadOnlyList<WorkoutBlock> orderedBlocks,
        ImportProvenance provenance,
        VisibilityScope? visibilityScope)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(orderedBlocks);

        var name = draft.Name ?? $"New Workout: {draft.Date:yyyy-MM-dd}";
        var description = Description.New(draft.Description);

        var workout = Workout.NewImported(
            name,
            description,
            user,
            provenance,
            visibilityScope: visibilityScope);
        
        for (var index = 0; index < orderedBlocks.Count; index++)
        {
            var block = orderedBlocks[index];

            block.UpdateVisibility(workout.Visibility, user);

            var assignment = WorkoutBlockAssignment.New(
                workoutId: workout.Id,
                workoutBlock: block,
                sequence: index + 1);

            workout.AddBlock(assignment);
        }

        workout.RecalculateEstimatedDuration(user);
        return workout;
    }

    private static void FlushPendingRows(
        List<WorkoutBlock> blocks,
        List<WorkoutImportRowDraft> pendingRows,
        User user,
        WorkoutImportBlockFactory blockFactory)
    {
        if (pendingRows.Count == 0)
        {
            return;
        }

        var block = blockFactory.CreateFromDraftRows(
            pendingRows.ToArray(),
            user);

        blocks.Add(block);

        pendingRows.Clear();
    }

    private void LogMaterializedBlocks(IReadOnlyList<WorkoutBlock> blocks)
    {
        logger.Log(
            nameof(WorkoutImportMaterializer),
            $"Created {blocks.Count} workout blocks.");

        var amrapSegments =
            blocks
                .SelectMany(block => block.Segments)
                .Where(segment => segment.WorkMode == WorkMode.MaxWorkInTime);
        foreach (var segment in amrapSegments)
        {
            logger.Log(
                nameof(WorkoutImportMaterializer),
                $"Materialized segment '{segment.Name}' · {segment.WorkMode} · Work window: {segment.TimeConstraint?.Duration:c} · " +
                $"Score type: {segment.ScoreType} · Targets: {string.Join(", ", segment.Intent.MeasurementTargets.Select(MeasurementTargetText.Format))} · " +
                $"Materialized steps: {segment.Steps.Count}");
        }
    }

    private void LogMaterializationPlan(
        WorkoutImportDraft draft,
        WorkoutImportCatalogs catalogs)
    {
        if (!logger.Enabled ||
            !logger.EnabledLevels.Contains(IAppLogger.AppLogLevel.Info))
        {
            return;
        }

        logger.Log(
            nameof(WorkoutImportMaterializer),
            WorkoutImportDraftDiagnosticFormatter.Format(draft));

        var exercises = catalogs.Exercises.GetAll().ToDictionary(exercise => exercise.Id);
        var equipmentNames = catalogs.Equipment.GetAll().ToDictionary(equipment => equipment.Id, equipment => equipment.Name);
        var resolvedSteps =
            draft.Rows
                .Where(row => !draft.Blocks.Any(block => block.IsFromRow(row)))
                .SelectMany(row => row.Steps)
                .Concat(draft.Blocks.SelectMany(block => block.Segments).SelectMany(segment => segment.Steps))
                .Distinct()
                .ToArray();
        foreach (var step in resolvedSteps.Where(step => step.TechniqueRequirements.Count > 0))
        {
            if (step.ExerciseId is not { } id || !exercises.TryGetValue(id, out var exercise))
            {
                continue;
            }

            foreach (var requirement in step.TechniqueRequirements)
            {
                var movements = exercise.Steps.Select(item => item.Movement)
                    .OfType<PRLab.Domain.Model.Entity.Movement>()
                    .Select(item => item.VariantOfId is { } parent
                        ? $"{item.Name} ({item.Technique}; variant of {item.VariantOf?.Name ?? parent.ToString()})"
                        : $"{item.Name} ({item.Technique?.ToString() ?? "unclassified"})");
                var compatible = requirement.RequiredTechnique is { } technique && exercise.HasTechnique(technique);
                logger.Log(
                    nameof(WorkoutImportMaterializer),
                    $"{requirement.Origin.Source.Reference} · {requirement.Origin.Source.Text} · Technique {requirement.Technique} · " +
                    $"{exercise.Name} · {string.Join(", ", movements)} · {(compatible ? "Satisfied by movement definition" : "Unresolved technique compatibility")}");
            }
        }

        var equipmentSteps = resolvedSteps.Where(step => step.EquipmentConfigurations.Count > 0);
        foreach (var step in equipmentSteps)
        {
            if (step.ExerciseId is not { } id || !exercises.TryGetValue(id, out var exercise))
            {
                continue;
            }

            try
            {
                var overrides = WorkoutImportEquipmentMapper.Resolve(step, exercise, catalogs.Equipment);
                var catalog = PRLab.Domain.Policies.ExerciseEquipmentResolver.Resolve(exercise);
                var effective = PRLab.Domain.Policies.ExerciseEquipmentResolver.Resolve(exercise, overrides);
                var inherited = catalog.Steps.SelectMany(item => item.Configurations).Select(Describe);
                var configured = overrides.Select(item =>
                {
                    var inheritedEquipment = catalog.Steps
                        .Where(scope => item.ExerciseStepId is null || scope.ExerciseStepId == item.ExerciseStepId)
                        .SelectMany(scope => scope.Configurations)
                        .Any(configuration => configuration.EquipmentId == item.Configuration.EquipmentId);
                    return $"{(inheritedEquipment ? "override" : "addition")} {Describe(item.Configuration)}";
                });
                var combined = effective.ExerciseWide.Concat(effective.Steps.SelectMany(item => item.Configurations)).Select(Describe);
                logger.Log(nameof(WorkoutImportMaterializer),
                    $"{exercise.Name} equipment plan · Catalog [{string.Join(", ", inherited)}] " +
                    $"· Workout [{string.Join(", ", configured)}] · Effective [{string.Join(", ", combined)}]");
            }
            catch (WorkoutImportMaterializationException exception)
            {
                logger.LogWarning(nameof(WorkoutImportMaterializer), exception.Message);
            }
        }

        foreach (var step in resolvedSteps.Where(step => step.Execution is not null))
        {
            if (step.ExerciseId is { } id && exercises.TryGetValue(id, out var exercise))
            {
                LogExecutionPlan(step, exercise, catalogs);
            }
        }

        foreach (var step in resolvedSteps.Where(step => step.AssistanceRequirements.Count > 0))
        {
            if (step.ExerciseId is { } id && exercises.TryGetValue(id, out var exercise))
            {
                LogAssistancePlan(step, exercise, catalogs);
            }
        }

        string Describe(PRLab.Domain.Model.Value.EquipmentConfiguration configuration)
        {
            var name = equipmentNames.GetValueOrDefault(configuration.EquipmentId, configuration.EquipmentId.ToString());
            var parts = new[]
            {
                name,
                configuration.Quantity is { } quantity ? $"× {quantity}" : null,
                configuration.Measurement is { } measurement
                    ? FormattableString.Invariant($"{measurement.Type} {measurement.Value} {measurement.Unit}")
                    : null,
                configuration.Usage?.ToString()
            };
            return string.Join(" ", parts.OfType<string>());
        }
    }

    private void LogAssistancePlan(WorkoutStepImportDraft draft, Exercise exercise, WorkoutImportCatalogs catalogs)
    {
        try
        {
            var equipment = WorkoutImportEquipmentMapper.Resolve(draft, exercise, catalogs.Equipment);
            var overrides = WorkoutImportAssistanceMapper.Resolve(draft, exercise, catalogs.Equipment, equipment);
            var effective = ExerciseAssistanceResolver.Resolve(exercise, overrides, equipment);
            var intrinsic = exercise.Steps.SelectMany(step => step.AssistanceConfigurations);
            var workout = overrides.SelectMany(item => item.Configurations);
            logger.Log(nameof(WorkoutImportMaterializer),
                $"{exercise.Name} assistance plan · Catalog [{Describe(intrinsic)}] " +
                $"· Workout [{Describe(workout)}] · Effective [{Describe(effective.Values.SelectMany(items => items))}]");
        }
        catch (WorkoutImportMaterializationException exception)
        {
            logger.LogWarning(nameof(WorkoutImportMaterializer), exception.Message);
        }

        string Describe(IEnumerable<PRLab.Domain.Model.Value.AssistanceConfiguration> configurations) =>
            string.Join(", ", configurations.Select(item =>
                $"{item.Mechanism} · {item.Effect}" +
                (item.EquipmentId is { } id ? $" · {catalogs.Equipment.GetRequiredById(id).Name}" : string.Empty) +
                (item.Instructions is { } instructions ? $" · {instructions}" : string.Empty)));
    }

    private void LogExecutionPlan(WorkoutStepImportDraft draft, Exercise exercise, WorkoutImportCatalogs catalogs)
    {
        try
        {
            var overrides = WorkoutImportExecutionMapper.Resolve(draft, exercise, catalogs);
            var executionOverride = overrides.SingleOrDefault();
            var target = WorkoutImportExecutionMapper.ResolveExerciseStep(exercise, draft.Execution?.TargetExerciseStepId);
            var effective = ExerciseExecutionResolver.Resolve(target, executionOverride);
            logger.Log(nameof(WorkoutImportMaterializer),
                $"{exercise.Name} execution plan · Catalog [{Describe(target.ExecutionDetails, target.Movement)}] " +
                $"· Workout [{Describe(executionOverride?.ExecutionDetails, target.Movement)}] " +
                $"· Effective [{Describe(effective, target.Movement)}]" +
                (executionOverride is null ? " · Satisfied by intrinsic exercise execution" : string.Empty));

            foreach (var cue in draft.Execution!.Cues.OfType<WorkoutStationaryExecutionSemantic>())
            {
                var positionId = WorkoutImportExecutionMapper.ResolvePosition(target.Movement, cue.Position, cue.Intent, catalogs);
                var position = target.Movement?.GetExecutionPosition(positionId)?.Name;
                var selector = WorkoutStationaryExecutionQualifier.SelectsDefaultPosition(cue.Position) ? "Movement default" : cue.Position;
                var duration = cue.DurationSeconds is { } seconds
                    ? $"{(cue.HasExplicitDuration ? "Explicit duration" : "Profile duration")} {seconds} s"
                    : "Duration unspecified";
                logger.Log(nameof(WorkoutImportMaterializer),
                    $"{cue.Origin.Source.Reference} · {cue.Origin.Source.Text} · {selector} → {position} · {duration}");
            }
        }
        catch (WorkoutImportMaterializationException exception)
        {
            logger.LogWarning(nameof(WorkoutImportMaterializer), exception.Message);
        }
    }

    private static string Describe(RepExecutionDetails? details, Movement? movement)
    {
        if (details is null || details.IsEmpty())
        {
            return "None";
        }

        var parts = new List<string>();
        AddPhase("Eccentric", details.Eccentric);
        AddPhase("Concentric", details.Concentric);
        foreach (var position in details.PositionExecutions)
        {
            var name = movement?.GetExecutionPosition(position.PositionId)?.Name ?? position.PositionId.ToString();
            var duration = position.DurationSeconds is { } seconds ? $" {seconds} s" : string.Empty;
            parts.Add($"{name} {position.Intent}{duration}");
        }
        if (details.Intent is { } intent)
        {
            parts.Add(intent);
        }

        return string.Join(", ", parts);

        void AddPhase(string name, RepPhaseExecutionDetails? phase)
        {
            if (phase is not null)
            {
                var duration = phase.DurationSeconds is { } seconds ? $" {seconds} s" : string.Empty;
                parts.Add($"{name} {phase.Intent}{duration}".TrimEnd());
            }
        }
    }
}
