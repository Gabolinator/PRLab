using PRLab.Application.Interface.DB.Seeding;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.Export.Exporter;

public class WorkoutJsonDataExporter(
    PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<WorkoutSeedJsonDto>
{
    public override EntityType Entity => EntityType.Workout;
    protected override async Task<IReadOnlyList<WorkoutSeedJsonDto>> CreateSeedDtosAsync(CancellationToken ct)
    {
        var workoutCatalog = await SeedCatalogBuilder.CreateWorkoutCatalog(db, ct);

        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        return workoutCatalog
            .GetAll()
            .OrderBy(workout => workout.Name)
            .Select(workout => WorkoutSeedJsonDto.FromWorkout(workout, equipment))
            .ToList();
    }
}