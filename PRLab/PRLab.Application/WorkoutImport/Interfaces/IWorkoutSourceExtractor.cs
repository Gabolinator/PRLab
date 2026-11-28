using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutSourceExtractor
{
    bool CanHandle(WorkoutImportSource source);

    Task<IExtractedWorkoutSource> ExtractAsync(
        WorkoutImportSource source,
        CancellationToken ct = default);
}