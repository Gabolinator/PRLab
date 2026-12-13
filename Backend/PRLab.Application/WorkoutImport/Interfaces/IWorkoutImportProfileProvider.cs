using PRLab.Application.WorkoutImport.Model.Profile;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportProfileProvider
{
    Task<WorkoutImportProfile> GetAsync(
        string? profileName = null,
        CancellationToken ct = default);
}