using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Utilities.Interface;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

public sealed class WorkoutImportMaterializer(IAppLogger logger) : IWorkoutImportMaterializer
{
    public Task<WorkoutImportMaterializationResult> MaterializeAsync(
        WorkoutImportDraft draft,
        UserId userId,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ct.ThrowIfCancellationRequested();

        var severeWarnings =
            draft.Warnings
                .Where(warning => warning.Severity == WorkoutImportIssueSeverity.Error)
                .Select(warning => new WorkoutImportMaterializationIssue(
                    WorkoutImportMaterializationIssueCode.InvalidDraft,
                    WorkoutImportMaterializationSeverity.Error,
                    warning.Message))
                .ToList();
        if (severeWarnings.Count > 0)
        {
            return Task.FromResult(WorkoutImportMaterializationResult.Failed(severeWarnings));
        }
        
        LogMaterializationPlan(draft);
        
        var blocks = CreateWorkoutBlocks(draft, userId);

        var pendingIssue = new WorkoutImportMaterializationIssue(
            WorkoutImportMaterializationIssueCode.NotImplemented,
            WorkoutImportMaterializationSeverity.Error,
            "Workout draft materialization is not implemented.");
        return Task.FromResult(WorkoutImportMaterializationResult.Failed([pendingIssue]));
    }

    private IReadOnlyList<WorkoutBlock> CreateWorkoutBlocks(
        WorkoutImportDraft draft,
        UserId userId)
    {
        var blocks = new List<WorkoutBlock>();
        var pendingRows = new List<WorkoutImportRowDraft>();

        var remainingBlockDrafts = draft.Blocks.ToList();

        foreach (var row in draft.Rows)
        {
            var matchingBlocks =
                remainingBlockDrafts
                    .Where(block => IsBlockFromRow(block, row))
                    .ToList();

            if (matchingBlocks.Count == 0)
            {
                pendingRows.Add(row);
                continue;
            }

            FlushPendingRows(
                blocks,
                pendingRows,
                userId);

            foreach (var blockDraft in matchingBlocks)
            {
                var block = CreateWorkoutBlockFromBlockDraft(
                    blockDraft,
                    userId);

                blocks.Add(block);

                remainingBlockDrafts.Remove(blockDraft);
            }
        }

        FlushPendingRows(
            blocks,
            pendingRows,
            userId);

        if (remainingBlockDrafts.Count > 0)
        {
            throw new InvalidOperationException(
                "Some explicit workout block drafts could not " +
                "be associated with their source rows.");
        }

        return blocks;
    }

    private void FlushPendingRows(
        List<WorkoutBlock> blocks,
        List<WorkoutImportRowDraft> pendingRows,
        UserId userId)
    {
        if (pendingRows.Count == 0)
        {
            return;
        }

        var block = CreateFromDraftRows(
            pendingRows.ToList(),
            userId);

        blocks.Add(block);

        pendingRows.Clear();
    }
    
    private static bool IsBlockFromRow(
        WorkoutBlockImportDraft block,
        WorkoutImportRowDraft row)
    {
        if (block.Segments.Count != 1 ||
            row.WorkWindows.Count != 1)
        {
            return false;
        }

        var segment = block.Segments[0];
        var workWindow = row.WorkWindows[0];

        return row.Order == block.Order &&
               workWindow.SourceText == block.Name &&
               segment.Name == block.Name &&
               workWindow.Mode == segment.WorkMode &&
               workWindow.DurationSeconds == segment.WorkWindowSeconds;
    }
    
    private WorkoutBlock CreateFromDraftRows(
        IReadOnlyList<WorkoutImportRowDraft> draftRows,
        UserId userId)
    {
        throw new NotImplementedException();
    }

    private WorkoutBlock CreateWorkoutBlockFromBlockDraft(
        WorkoutBlockImportDraft block,
        UserId userId)
    {
        throw new NotImplementedException();
    }
    
    private void LogMaterializationPlan(WorkoutImportDraft draft)
    {
        if (logger.Enabled)
        {
            logger.Log(nameof(WorkoutImportMaterializer), WorkoutImportDraftDiagnosticFormatter.Format(draft));
        }
    }
}
