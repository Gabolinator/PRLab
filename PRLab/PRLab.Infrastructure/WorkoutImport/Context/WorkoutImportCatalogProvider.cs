using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;

namespace PRLab.Infrastructure.WorkoutImport.Context;

public sealed class WorkoutImportCatalogProvider(
    PRLabPgDBContext db)
    : IWorkoutImportCatalogProvider
{
    public async Task<WorkoutImportCatalogs> GetAsync(
        CancellationToken ct = default)
    {
        var exercises =
            await SeedCatalogBuilder.CreateExerciseCatalog(
                db,
                ct,
                includeAliases: true,
                track: true);

        var equipment =
            await SeedCatalogBuilder.CreateEquipmentCatalog(
                db,
                ct,
                track: true,
                includeAliases: true);

        return new WorkoutImportCatalogs(
            exercises,
            equipment);
    }
}