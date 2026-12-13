using PRLab.Application.WorkoutImport.Context;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportContextFactory
{
    Task<WorkoutImportContext> CreateAsync(
        string? profileName = null,
        CancellationToken ct = default);
}