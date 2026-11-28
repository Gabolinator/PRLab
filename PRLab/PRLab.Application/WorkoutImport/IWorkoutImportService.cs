using PRLab.Application.WorkoutImport.Model;

namespace PRLab.Application.WorkoutImport;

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