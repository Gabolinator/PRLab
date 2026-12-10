using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;

namespace PRLab.Infrastructure.WorkoutImport.Context;

public sealed class WorkoutImportCatalogProvider(
    PRLabPgDBContext db)
    : IWorkoutImportCatalogProvider
{
    public async Task<WorkoutImportCatalogs> GetAsync(
        CancellationToken ct = default,
        IReadOnlyCollection<string>? positionMappingMovements = null)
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

        var movementKeys = positionMappingMovements?.Select(FormatingUtilities.NormalizeNameKey).Distinct().ToArray() ?? [];
        var movements = movementKeys.Length == 0
            ? []
            : await db.Movements.AsNoTracking()
                .Where(movement => !movement.Audit.IsDeleted && movementKeys.Contains(movement.NameKey))
                .Include(movement => movement.ExecutionPositions)
                .ToListAsync(ct);

        return new WorkoutImportCatalogs(exercises, equipment) { PositionMappingMovements = movements };
    }
}
