using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class WorkoutJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<Workout, WorkoutSeedJsonDto>
{
    public override EntityType Entity => EntityType.Workout;

    protected override async Task<IReadOnlyCollection<Workout>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateWorkoutCatalog(db, ct);
        return catalog.GetAll();
    }

    protected override async Task<IReadOnlyList<WorkoutSeedJsonDto>> CreateSeedDtosAsync(IReadOnlyCollection<Workout> entities, CancellationToken ct)
    {
        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        return entities
            .OrderBy(entity => entity.Name)
            .Select(entity => WorkoutSeedJsonDto.FromWorkout(entity, equipment))
            .ToList();
    }
}
