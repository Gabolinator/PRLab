using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Identifier;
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

        var pendingIssue = new WorkoutImportMaterializationIssue(
            WorkoutImportMaterializationIssueCode.NotImplemented,
            WorkoutImportMaterializationSeverity.Error,
            "Workout draft materialization is not implemented.");
        return Task.FromResult(WorkoutImportMaterializationResult.Failed([pendingIssue]));
    }

    private void LogMaterializationPlan(WorkoutImportDraft draft)
    {
        if (logger.Enabled)
        {
            logger.Log(nameof(WorkoutImportMaterializer), WorkoutImportDraftDiagnosticFormatter.Format(draft));
        }
    }
}
