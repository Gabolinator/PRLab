using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Domain.Utilities.Interface;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Result;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport;

public sealed class WorkoutImportService(
    IWorkoutImportExtractorCoordinator extractor,
    IWorkoutImportInterpreterCoordinator interpreter,
    IWorkoutImportContextFactory contextFactory,
    IWorkoutImportDraftNormalizer normalizer,
    IWorkoutImportDraftValidator validator,
    IAppLogger logger)
    : IWorkoutImportService
{
    
    public async Task<WorkoutImportResult> InterpretAsync(
        IExtractedWorkoutSource extractedSource,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        var interpretedDrafts = await interpreter.InterpretAsync(
            extractedSource,
            context,
            ct);

        ct.ThrowIfCancellationRequested();
        var drafts =
            normalizer.Normalize(interpretedDrafts, context)
                .Select(WorkoutImportStructureResolver.Resolve)
                .ToArray();
        var validation = await validator.ValidateAsync(drafts, context, ct);

        var errorCount = validation.Issues.Count(issue => issue.Severity == WorkoutImportValidationSeverity.Error);
        var warningCount = validation.Issues.Count(issue => issue.Severity == WorkoutImportValidationSeverity.Warning);
        
        logger.Log(
            nameof(WorkoutImportService),
            $"Workout import validation completed: {errorCount} errors, {warningCount} warnings.");
        
        return new WorkoutImportResult
        {
            ExtractedSource = extractedSource,
            Drafts = drafts,
            Validation = validation
        };
    }
    
    public async Task<WorkoutImportResult> ExtractAndInterpretAsync(
        string filePath,
        string? profile,
        CancellationToken ct = default)
    {
        var context = await contextFactory.CreateAsync(
            profile,
            ct);
        
        return await ExtractAndInterpretAsync(filePath, context, ct);
    }
    
    public async Task<WorkoutImportResult> ExtractAndInterpretAsync(
        string filePath,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(context);

        var extractedSource = await extractor.ExtractAsync(
            filePath,
            ct);

        logger.Log(
            nameof(WorkoutImportService),
            "Workout source extracted successfully.");

        return await InterpretAsync(
            extractedSource,
            context,
            ct);
    }
}
