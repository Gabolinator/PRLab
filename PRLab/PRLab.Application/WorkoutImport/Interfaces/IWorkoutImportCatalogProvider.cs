using PRLab.Application.WorkoutImport.Context;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportCatalogProvider
{
    Task<WorkoutImportCatalogs> GetAsync(
        CancellationToken ct = default,
        IReadOnlyCollection<string>? positionMappingMovements = null);
}
