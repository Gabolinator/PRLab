using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Utilities.Interface;
using PRLab.Application.WorkoutImport.Model.Semantic;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

public sealed class WorkoutImportMaterializer(
    IAppLogger logger)
    : IWorkoutImportMaterializer
{
    public Task<WorkoutImportMaterializationResult> MaterializeAsync(
        WorkoutImportDraft draft,
        User user,
        WorkoutImportCatalogs catalogs,
        CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(draft);
            ArgumentNullException.ThrowIfNull(user);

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

            LogMaterializationPlan(draft);

            var blockFactory =
                new WorkoutImportBlockFactory(catalogs);
            
            IReadOnlyList<WorkoutBlock> blocks;
            
            try
            {
                blocks = CreateWorkoutBlocks(draft, user, blockFactory, ct);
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

            logger.Log(
                nameof(WorkoutImportMaterializer),
                $"Created {blocks.Count} workout blocks.");

            // TODO: Construct the Workout aggregate
            // and assign the materialized blocks.

            var pendingIssue = new WorkoutImportMaterializationIssue(
                WorkoutImportMaterializationIssueCode.NotImplemented,
                WorkoutImportMaterializationSeverity.Error,
                "Workout draft materialization is not implemented.");

            return Task.FromResult(WorkoutImportMaterializationResult.Failed(
                [pendingIssue, .. blockFactory.Warnings]));
        }
        catch (Exception exception1)
        {
            return Task.FromException<WorkoutImportMaterializationResult>(exception1);
        }
    }

    private static IReadOnlyList<WorkoutBlock> CreateWorkoutBlocks(
        WorkoutImportDraft draft,
        User user,
        WorkoutImportBlockFactory blockFactory,
        CancellationToken ct)
    {
        var blocks = new List<WorkoutBlock>();
        var pendingRows = new List<WorkoutImportRowDraft>();

        var remainingBlockDrafts = draft.Blocks.ToList();

        foreach (var row in draft.Rows)
        {
            ct.ThrowIfCancellationRequested();

            var equipment = row.RowSemanticItems.OfType<WorkoutEquipmentSemantic>().FirstOrDefault();
            if (equipment is not null)
            {
                throw new WorkoutImportMaterializationException(
                    WorkoutImportMaterializationIssueCode.NotImplemented,
                    $"Row '{row.SourceReference}' has equipment '{equipment.Name}' with no resolved exercise assignment.");
            }

            var timeCap = row.RowSemanticItems.OfType<WorkoutTimeCapSemantic>().FirstOrDefault();
            if (timeCap is not null)
            {
                throw new WorkoutImportMaterializationException(
                    WorkoutImportMaterializationIssueCode.NotImplemented,
                    $"Row '{row.SourceReference}' has a {timeCap.Seconds}-second time cap that requires segment scheduling.");
            }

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
                user,
                blockFactory);

            foreach (var blockDraft in matchingBlocks)
            {
                var block = blockFactory.CreateFromBlockDraft(
                    blockDraft,
                    user);

                blocks.Add(block);

                remainingBlockDrafts.Remove(blockDraft);
            }
        }

        FlushPendingRows(
            blocks,
            pendingRows,
            user,
            blockFactory);

        if (remainingBlockDrafts.Count > 0)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidBlock,
                $"{remainingBlockDrafts.Count} explicit workout block " +
                "drafts could not be associated with their source rows.");
        }

        return blocks;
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
               (block.SourceRowReference is null || block.SourceRowReference == row.SourceReference) &&
               workWindow.SourceText == block.Name &&
               segment.Name == block.Name &&
               workWindow.Mode == segment.WorkMode &&
               workWindow.DurationSeconds == segment.WorkWindowSeconds;
    }

    private void LogMaterializationPlan(
        WorkoutImportDraft draft)
    {
        if (!logger.Enabled ||
            !logger.EnabledLevels.Contains(IAppLogger.AppLogLevel.Info))
        {
            return;
        }

        logger.Log(
            nameof(WorkoutImportMaterializer),
            WorkoutImportDraftDiagnosticFormatter.Format(draft));
    }
}
