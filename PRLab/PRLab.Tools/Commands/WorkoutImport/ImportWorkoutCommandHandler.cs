using System.Globalization;
using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Domain.Utilities.Interface;
using PRLab.Tools.Model;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Infrastructure.WorkoutImport.Materialization;

namespace PRLab.Tools.Commands.WorkoutImport;

public sealed class ImportWorkoutCommandHandler(
    IWorkoutImportService importService,
    IWorkoutImportMaterializer materializer,
    ICurrentUserService userService,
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

        var currentUser = await userService.GetCurrentUserAsync(ct);
        if (currentUser == null)
        {
            logger.LogError($"{nameof(ImportWorkoutCommandHandler)} could not find current user");
            return;
        }

        var materializationResults = new List<WorkoutImportMaterializationResult>(); 
        foreach (var draft in importResult.Drafts)
        { 
           var materializationResult = await materializer.MaterializeAsync(draft, currentUser.Id, ct);
           materializationResults.Add(materializationResult); 
        }
    }

    private void LogValidationIssue(WorkoutImportValidationIssue issue)
    {
        const string context = "Workout import validation";
        var location = issue.Location;
        var headingParts = new[]
        {
            location?.WorkoutDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            location?.Order is { } order ? $"#{order}" : null,
            location?.ExerciseName,
            location?.SourceReference,
            $"[{issue.Code}]"
        };
        var heading = string.Join(" · ", headingParts.Where(part => !string.IsNullOrWhiteSpace(part)));
        var message = $"{heading}{Environment.NewLine}{issue.Message}";
        if (!string.IsNullOrWhiteSpace(location?.SourceText))
        {
            message += $"{Environment.NewLine}  Source: {location.SourceText.ReplaceLineEndings(" ")}";
        }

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
