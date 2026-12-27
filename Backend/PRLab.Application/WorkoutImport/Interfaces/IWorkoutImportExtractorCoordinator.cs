using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportExtractorCoordinator
{
    Task<IExtractedWorkoutSource> ExtractAsync(WorkoutImportSource source, CancellationToken ct = default);

    Task<IExtractedWorkoutSource> ExtractAsync(
        string? filePath,
        CancellationToken ct = default);
}
