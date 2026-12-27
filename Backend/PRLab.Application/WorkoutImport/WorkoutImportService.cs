using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Result;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Provenance;

namespace PRLab.Application.WorkoutImport;

public sealed class WorkoutImportService(
    IWorkoutImportExtractorCoordinator extractor,
    IWorkoutImportInterpreterCoordinator interpreter,
    IWorkoutImportContextFactory contextFactory,
    IWorkoutImportDraftNormalizer normalizer,
    IWorkoutImportDraftValidator validator,
    IClock clock,
    IAppLogger logger)
    : IWorkoutImportService
{
    
    public async Task<WorkoutImportResult> InterpretAsync(
        IExtractedWorkoutSource extractedSource,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(extractedSource);
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var sourceName = extractedSource.SourceName;
        if (extractedSource.SourceType == ImportSourceType.File && sourceName is not null)
        {
            sourceName = Path.GetFileName(sourceName.Replace('\\', '/'));
        }

        var provenance = ImportProvenance.New(
            sourceType: extractedSource.SourceType,
            importedAt: clock.UtcNow,
            sourceName: sourceName,
            importProfile: context.Profile.Name).WithProfileFingerprint(context.Profile.ContentFingerprint);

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
            ImportProvenance = provenance,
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

    public async Task<WorkoutImportResult> ExtractAndInterpretAsync(
        WorkoutImportSource source, WorkoutImportContext context, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(context);
        var extracted = await extractor.ExtractAsync(source, ct);
        logger.Log(nameof(WorkoutImportService), "Workout source extracted successfully.");
        return await InterpretAsync(extracted, context, ct);
    }
}
