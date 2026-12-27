using PRLab.Application.Features.Workout;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Result;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

public sealed class WorkoutReviewProjector(IWorkoutImportMaterializer materializer)
{
    public async Task<WorkoutAnalysisResult> ProjectAsync(WorkoutImportResult result, WorkoutImportCatalogs catalogs, User user, CancellationToken ct)
    {
        var workouts = new List<WorkoutReviewItem>();
        var diagnostics = new List<WorkoutReviewDiagnostic>();
        foreach (var draft in result.Drafts)
        {
            ct.ThrowIfCancellationRequested();
            var id = Guid.NewGuid();
            diagnostics.AddRange(draft.Warnings.Select(warning => new WorkoutReviewDiagnostic(id, null, "", warning.Message, warning.Severity == WorkoutImportIssueSeverity.Error)));
            diagnostics.AddRange(result.Validation.Issues.Where(issue => issue.Location?.WorkoutDate is null || issue.Location.WorkoutDate == draft.SourceItemDate)
                .Select(issue => new WorkoutReviewDiagnostic(id, null, "", issue.Message, issue.Severity == WorkoutImportValidationSeverity.Error, issue.Location?.SourceReference, issue.Location?.SourceText)));
            var reviewDraft = PreserveUnresolvedExercises(draft);
            WorkoutImportMaterializationResult materialized;
            try
            {
                materialized = await materializer.MaterializeAsync(reviewDraft, user, catalogs, result.ImportProvenance, ct);
            }
            catch (Exception exception) when (Recoverable(exception))
            {
                materialized = WorkoutImportMaterializationResult.Failed([new WorkoutImportMaterializationIssue(
                    WorkoutImportMaterializationIssueCode.InvalidDraft, WorkoutImportMaterializationSeverity.Error, exception.Message)]);
            }
            diagnostics.AddRange(materialized.Issues.Select(issue => new WorkoutReviewDiagnostic(id, null, "", issue.Message, issue.Severity == WorkoutImportMaterializationSeverity.Error)));
            var blocks = materialized.MaterializedWorkout is { } workout
                ? workout.Blocks.Select(assignment => MapBlock(assignment.WorkoutBlock, assignment.Sequence)).ToArray()
                : RecoverBlocks(reviewDraft, user, catalogs, id, diagnostics);
            workouts.Add(new WorkoutReviewItem(id, draft.Name ?? $"New Workout: {draft.Date:yyyy-MM-dd}", draft.Description,
                materialized.MaterializedWorkout?.EstimatedDuration, blocks,
                result.ImportProvenance.WithSourceItem(draft.SourceItemIdentifier, draft.ContentFingerprint, draft.SourceItemDate),
                PendingCorrections: diagnostics.Where(issue => issue.WorkoutId == id && issue.ElementId.HasValue && issue.IsError).ToArray()));
        }
        return new WorkoutAnalysisResult(new WorkoutAnalysisReview(Guid.NewGuid(), 0, workouts), diagnostics);
    }

    private static WorkoutImportDraft PreserveUnresolvedExercises(WorkoutImportDraft draft)
    {
        var rows = draft.Rows.ToArray();
        var blocks = draft.Blocks.ToArray();
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            var unresolved = row.ExerciseParts.Where(part => part.ExerciseId is null && part.Warning is not null).ToArray();
            if (unresolved.Length == 0) continue;
            var replacements = new Dictionary<WorkoutStepImportDraft, WorkoutStepImportDraft>(ReferenceEqualityComparer.Instance);
            var added = new List<WorkoutStepImportDraft>();
            var unassigned = row.Steps.Where(step => step.StepKind == WorkoutStepKind.Exercise && step.ExerciseId is null).ToList();
            foreach (var part in unresolved)
            {
                var matched = unresolved.Length == 1 ? unassigned.ToArray() :
                    unassigned.Where(step => step.SourceReference == part.SourceReference).Take(1).ToArray();
                if (matched.Length == 0 && unassigned.Count > 0)
                    matched = [unassigned[0]];

                if (matched.Length == 0)
                {
                    added.Add(new WorkoutStepImportDraft
                    {
                        SourceText = part.SourceText, SourceReference = part.SourceReference ?? row.SourceReference,
                        SourceOffset = part.SourceOffset, ExerciseName = part.ExerciseName ?? part.MatchedText ?? part.SourceText,
                        StepKind = WorkoutStepKind.Exercise,
                        Notes = part.SourceText
                    });
                    continue;
                }

                foreach (var step in matched)
                {
                    replacements.Add(step, step with
                    {
                        ExerciseName = part.ExerciseName ?? part.MatchedText ?? part.SourceText,
                        SourceText = string.Join(" · ", new[] { part.SourceText, step.SourceText }.Distinct()),
                        SourceReference = step.SourceReference ?? part.SourceReference ?? row.SourceReference
                    });
                    unassigned.Remove(step);
                }
            }

            WorkoutStepImportDraft Replace(WorkoutStepImportDraft step) =>
                replacements.TryGetValue(step, out var replacement) ? replacement : step;

            WorkoutStepImportDraft[] OrderSteps(IEnumerable<WorkoutStepImportDraft> steps) =>
                row.StandaloneBlockHeading is not null || row.RowSemanticItems.OfType<WorkoutCircuitRepeatSemantic>().Any()
                    ? steps.OrderBy(step => step.SourceOffset ?? int.MaxValue).ToArray()
                    : steps.ToArray();

            rows[index] = row with { Steps = OrderSteps(row.Steps.Select(Replace).Concat(added)) };
            for (var blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
            {
                if (!blocks[blockIndex].IsFromRow(row)) continue;
                var segments = blocks[blockIndex].Segments.Select(segment => segment with
                {
                    Steps = segment.Steps.Select(Replace).ToArray()
                }).ToArray();
                if (segments.Length == 0)
                    segments = [new WorkoutSegmentImportDraft { Name = "Unresolved exercises", Steps = rows[index].Steps }];
                else if (added.Count > 0)
                    segments[0] = segments[0] with { Steps = OrderSteps(segments[0].Steps.Concat(added)) };
                blocks[blockIndex] = blocks[blockIndex] with { Segments = segments };
                break;
            }
        }
        return draft with { Rows = rows, Blocks = blocks };
    }
    private static WorkoutBlockAssignmentInput[] RecoverBlocks(WorkoutImportDraft draft, User user, WorkoutImportCatalogs catalogs,
        Guid workoutId, List<WorkoutReviewDiagnostic> diagnostics)
    {
        var blocks = new List<WorkoutBlockAssignmentInput>();
        var pending = new List<WorkoutImportRowDraft>();
        var remaining = draft.Blocks.ToList();
        foreach (var row in draft.Rows)
        {
            var matching = remaining.Where(block => block.IsFromRow(row)).ToArray();
            if (matching.Length == 0)
            {
                pending.Add(row);
                continue;
            }
            FlushRows();
            foreach (var block in matching)
            {
                blocks.Add(RecoverBlock(block, blocks.Count + 1, user, catalogs, workoutId, diagnostics));
                remaining.Remove(block);
            }
        }
        FlushRows();
        foreach (var block in remaining)
            blocks.Add(RecoverBlock(block, blocks.Count + 1, user, catalogs, workoutId, diagnostics));
        return blocks.ToArray();

        void FlushRows()
        {
            if (pending.Count == 0) return;
            var general = new WorkoutBlockImportDraft
            {
                Name = "General Training",
                Segments = pending.Select(row => new WorkoutSegmentImportDraft
                {
                    Name = row.SourceText.Length > 150 ? row.SourceText[..150] : row.SourceText,
                    WorkMode = row.WorkWindows.FirstOrDefault()?.Mode ?? WorkMode.FixedWork,
                    WorkWindowSeconds = row.WorkWindows.FirstOrDefault()?.DurationSeconds,
                    Steps = row.Steps.Count > 0 ? row.Steps : [new WorkoutStepImportDraft { SourceText = row.SourceText, SourceReference = row.SourceReference, StepKind = WorkoutStepKind.Exercise }]
                }).ToArray()
            };
            blocks.Add(RecoverBlock(general, blocks.Count + 1, user, catalogs, workoutId, diagnostics));
            pending.Clear();
        }
    }

    private static WorkoutBlockAssignmentInput RecoverBlock(WorkoutBlockImportDraft draft, int sequence, User user,
        WorkoutImportCatalogs catalogs, Guid workoutId, List<WorkoutReviewDiagnostic> diagnostics)
    {
        var blockFactory = new WorkoutImportBlockFactory(catalogs);
        try
        {
            return MapBlock(blockFactory.CreateFromBlockDraft(draft, user), sequence);
        }
        catch (Exception exception) when (Recoverable(exception))
        {
            var id = WorkoutBlockAssignmentId.New();
            diagnostics.Add(new(workoutId, id.Value, "block", exception.Message, true, draft.SourceRowReference));
            var block = WorkoutBlock.NewImported("Unresolved block", WorkoutBlockType.Custom, user, BlockRepeatPrescription.Once());
            try { block = blockFactory.CreateFromBlockDraft(draft with { Segments = [] }, user); }
            catch (Exception fallback) when (Recoverable(fallback)) { }
            return new WorkoutBlockAssignmentInput
            {
                Id = id, Sequence = sequence,
                Block = new WorkoutBlockInput
                {
                    Name = draft.Name, BlockType = draft.BlockType ?? block.BlockType, RepeatPrescription = block.BlockRepeatPrescription,
                    Segments = draft.Segments.OrderBy(segment => segment.Order ?? int.MaxValue)
                        .Select((segment, index) => RecoverSegment(segment, index + 1, block.Id, catalogs, workoutId, diagnostics,
                            draft.Intensity is { } intensity ? [MeasurementTarget.Qualitative(intensity)] : [])).ToArray()
                }
            };
        }
    }

    private static WorkoutSegmentInput RecoverSegment(WorkoutSegmentImportDraft draft, int sequence, WorkoutBlockId blockId,
        WorkoutImportCatalogs catalogs, Guid workoutId, List<WorkoutReviewDiagnostic> diagnostics, IReadOnlyList<MeasurementTarget>? defaultIntensity)
    {
        var warnings = new List<WorkoutImportMaterializationIssue>();
        var steps = new WorkoutImportStepFactory(catalogs, warnings);
        var factory = new WorkoutImportSegmentFactory(steps);
        try { return MapSegment(factory.CreateSegmentFromDraft(blockId, sequence, draft, defaultIntensity)); }
        catch (Exception exception) when (Recoverable(exception))
        {
            WorkoutBlockSegment segment;
            try { segment = factory.CreateSegmentFromDraft(blockId, sequence, draft with { Steps = [] }, defaultIntensity); }
            catch (Exception fallback) when (Recoverable(fallback))
            {
                segment = WorkoutBlockSegment.NewWithId(WorkoutBlockSegmentId.New(), blockId,
                    "Unresolved segment", sequence,
                    WorkMode.FixedWork, WorkIntentPrescription.New(WorkIntent.Normal, null), WorkoutScoreType.None);
            }
            diagnostics.Add(new(workoutId, segment.Id.Value, "segment", exception.Message, true));
            return MapSegment(segment) with
            {
                Name = draft.Name,
                Steps = draft.Steps.Select((step, index) =>
                {
                    try { return MapStep(steps.CreateStepFromDraft(segment, index + 1, step)); }
                    catch (Exception error) when (Recoverable(error))
                    {
                        var id = WorkoutBlockSegmentStepId.New();
                        diagnostics.Add(new(workoutId, id.Value, "step", error.Message, true, step.SourceReference, step.SourceText));
                        WorkoutStepPrescription? prescription = null;
                        try { prescription = WorkoutImportStepPrescriptionFactory.CreateWorkoutStepPrescriptionFromDraft(step, segment.Intent.WorkIntent, [], [], []); }
                        catch (Exception fallback) when (Recoverable(fallback)) { }
                        return new WorkoutStepInput { Id = id, Sequence = index + 1, StepKind = step.StepKind,
                            ExerciseId = step.ExerciseId, Prescription = step.StepKind == WorkoutStepKind.Exercise ? prescription ?? WorkoutStepPrescription.New() : null,
                            Notes = step.Notes ?? (step.StepKind == WorkoutStepKind.Instruction ? step.SourceText : null) };
                    }
                }).ToArray()
            };
        }
    }

    private static bool Recoverable(Exception exception) => exception is ArgumentException or InvalidOperationException or PRLab.Application.WorkoutImport.Exceptions.WorkoutImportException or NotImplementedException;

    private static WorkoutBlockAssignmentInput MapBlock(WorkoutBlock block, int sequence) => new()
    {
        Id = WorkoutBlockAssignmentId.New(), Sequence = sequence,
        Block = new WorkoutBlockInput { Name = block.Name, BlockType = block.BlockType, RepeatPrescription = block.BlockRepeatPrescription,
            Segments = block.Segments.Select(MapSegment).ToArray() }
    };

    private static WorkoutSegmentInput MapSegment(WorkoutBlockSegment segment) => new()
    {
        Id = segment.Id, Name = segment.Name, Sequence = segment.Sequence, WorkMode = segment.WorkMode,
        Intent = segment.Intent, ScoreType = segment.ScoreType, TimeConstraint = segment.TimeConstraint,
        IntervalPrescription = segment.IntervalPrescription, EstimatedSegmentDuration = segment.EstimatedSegmentDuration,
        RestAfterStep = segment.RestAfterStep, RestAfterSegment = segment.RestAfterSegment, Steps = segment.Steps.Select(MapStep).ToArray()
    };

    private static WorkoutStepInput MapStep(PRLab.Domain.Model.Value.WorkoutValue.WorkoutBlockSegmentStep step) => new()
    {
        Id = step.Id, StepKind = step.StepKind, Sequence = step.Sequence, ExerciseId = step.ExerciseId,
        Notes = step.Notes, Rest = step.Rest, Prescription = step.Prescription
    };
}






