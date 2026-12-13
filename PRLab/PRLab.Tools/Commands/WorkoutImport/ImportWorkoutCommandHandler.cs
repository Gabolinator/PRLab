using System.Globalization;
using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutFormatting;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Persistence;
using PRLab.Domain.Utilities.Interface;
using PRLab.Tools.Model;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Application.WorkoutImport.Result;
using PRLab.Infrastructure.DB.Helpers;

namespace PRLab.Tools.Commands.WorkoutImport;

public sealed class ImportWorkoutCommandHandler(
    IWorkoutImportService importService,
    IWorkoutImportMaterializer materializer,
    ICurrentUserService userService,
    IWorkoutImportContextFactory contextFactory,
    IAppLogger logger,
    IWorkoutFormattingService formattingService,
    WorkoutImportPersistenceService persistenceService)
{
    public async Task HandleAsync(
        PRToolCommandInputData inputData,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(inputData);
        ct.ThrowIfCancellationRequested();

        if (!inputData.IsValidForWorkoutImport())
        {
            logger.LogWarning(
                "Workout import requires a valid file path.");

            return;
        }

        var filePath = inputData.FilePath!;
        
        WorkoutImportResult importResult;
        WorkoutImportContext context;
        try
        {
            context = await contextFactory.CreateAsync(
                inputData.GetOptionValue(ToolCommandOption.Profile),
                ct);

            
            importResult =
                await importService.ExtractAndInterpretAsync(
                    filePath,
                    context,
                    ct);
        }
        catch (WorkoutImportException exception)
        {
            logger.LogError(nameof(ImportWorkoutCommandHandler), exception.Message);
            return;
        }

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
        var persist = inputData.HasOption(ToolCommandOption.Persist);
        var persistenceResults = new List<WorkoutImportPersistenceResult>();
        var equipmentNames = context.Catalogs.Equipment.GetAll().ToDictionary(item => item.Id, item => item.Name);
        var sourceProvenance = importResult.ImportProvenance;
        foreach (var draft in importResult.Drafts)
        {
            ct.ThrowIfCancellationRequested();
           
            var materializationResult = await materializer.MaterializeAsync(
                draft,
                currentUser,
                context.Catalogs,
                sourceProvenance,
                ct);

            materializationResults.Add(materializationResult);

            foreach (var issue in materializationResult.Issues)
            {
                LogMaterializationIssue(draft.Date, issue);
            }

            if (materializationResult.IsSuccess && materializationResult.MaterializedWorkout is { } workout)
            {
                WorkoutProvenanceLogger.Log(logger, workout.Provenance);

                var formattedWorkout = formattingService.FormatWorkout(workout, equipmentNames: equipmentNames);
                logger.Log(nameof(ImportWorkoutCommandHandler), $"{Environment.NewLine}{formattedWorkout}");

                var persistence = await persistenceService.PersistAsync(workout, persist, ct);
                persistenceResults.Add(persistence);
                LogPersistenceResult(draft.Date, persistence);
            }
        }

        var succeeded = materializationResults.Count(result => result.IsSuccess);
        var failed = materializationResults.Count - succeeded;
        logger.Log(
            nameof(ImportWorkoutCommandHandler),
            $"Workout import materialization completed. {materializationResults.Count} workouts processed, " +
            $"{succeeded} succeeded, {failed} failed.");

        logger.Log(
            "Workout import persistence",
            persist
                ? $"Workout import persistence completed. " +
                  $"{persistenceResults.Count(result => result.Status == WorkoutImportPersistenceStatus.Persisted)} saved, " +
                  $"{persistenceResults.Count(result => result.Status == WorkoutImportPersistenceStatus.Failed)} failed, " +
                  $"{persistenceResults.Count(result => result.Status == WorkoutImportPersistenceStatus.SkippedDuplicate)} duplicates skipped."
                : $"Dry run. Use {PRToolCommandHelper.GetPrimaryOptionAlias(ToolCommandOption.Persist)} to save materialized workouts.");
    }

    private void LogPersistenceResult(DateTime date, WorkoutImportPersistenceResult result)
    {
        const string context = "Workout import persistence";
        var workoutDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        switch (result.Status)
        {
            case WorkoutImportPersistenceStatus.Persisted:
                logger.Log(context, $"{workoutDate} · Saved workout {result.WorkoutId}.");
                break;
            case WorkoutImportPersistenceStatus.SkippedDuplicate:
                logger.Log(context, $"{workoutDate} · Skipped duplicate of workout {result.WorkoutId}.");
                break;
            case WorkoutImportPersistenceStatus.Failed:
                logger.LogError(context, $"{workoutDate} · Could not save workout. {result.Error}");
                break;
        }
    }

    private void LogMaterializationIssue(DateTime date, WorkoutImportMaterializationIssue issue)
    {
        const string context = "Workout import materialization";
        var workoutDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var message = $"{workoutDate} · [{issue.Code}] {issue.Message}";

        if (issue.Severity == WorkoutImportMaterializationSeverity.Error)
        {
            logger.LogError(context, message);
        }
        else
        {
            logger.LogWarning(context, message);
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
