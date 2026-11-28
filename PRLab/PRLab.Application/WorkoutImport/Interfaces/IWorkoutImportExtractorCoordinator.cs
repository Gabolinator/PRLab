using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportExtractorCoordinator
{
    Task<IExtractedWorkoutSource> ExtractAsync(
        string? filePath,
        CancellationToken ct = default);
}