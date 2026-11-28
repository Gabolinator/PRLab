using PRLab.Application.WorkoutImport;
using PRLab.Application.WorkoutImport.Model;
using PRLab.Domain.Utilities.Interface;
using PRLab.Tools.Model;

namespace PRLab.Tools.Commands;

public sealed class ImportWorkoutCommandHandler(
    IWorkoutImportService importService,
    IAppLogger logger)
{
    public async Task HandleAsync(
        PRToolCommandInputData inputData,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(inputData);

        if (!inputData.IsValidForWorkoutImport())
        {
            logger.LogWarning(
                "Workout import requires a valid file path.");

            return;
        }

        var filePath = inputData.FilePath!;

        var importResult = await importService.ExtractAndInterpretAsync(filePath, inputData.Profile, ct);
        foreach (var issue in importResult.Validation.Issues)
        {
            LogValidationIssue(issue);
        }
    }

    private void LogValidationIssue(WorkoutImportValidationIssue issue)
    {
        const string context = "Workout import validation";
        var source = string.IsNullOrWhiteSpace(issue.SourceReference) ? string.Empty : $"{issue.SourceReference} · ";
        var message = $"[{issue.Code}] {source}{issue.Message}";

        switch (issue.Severity)
        {
            case WorkoutImportValidationSeverity.Error:
                logger.LogError(context, message);
                break;
            case WorkoutImportValidationSeverity.Warning:
                logger.LogWarning(context, message);
                break;
            default:
                logger.Log(context, message);
                break;
        }
    }
}
