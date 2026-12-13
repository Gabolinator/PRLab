using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.DuplicateDetection;

public interface IWorkoutImportDuplicateDetector
{
    Task<WorkoutId?> FindDuplicateAsync(Workout workout, CancellationToken ct = default);
}
