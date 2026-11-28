using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Result;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportService
{
    Task<WorkoutImportResult> ExtractAndInterpretAsync(
        string filePath,
        string? profile,
        CancellationToken ct = default);

    Task<WorkoutImportResult> InterpretAsync(
        IExtractedWorkoutSource extractedSource,
        WorkoutImportContext context,
        CancellationToken ct = default);
}