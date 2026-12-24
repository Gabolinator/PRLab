using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class ExerciseJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<Exercise, ExerciseSeedJsonDto>
{
    public override EntityType Entity => EntityType.Exercise;

    protected override async Task<IReadOnlyCollection<Exercise>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct, includeAliases: true);
        return catalog.GetAll();
    }

    protected override async Task<IReadOnlyList<ExerciseSeedJsonDto>> CreateSeedDtosAsync(IReadOnlyCollection<Exercise> entities, CancellationToken ct)
    {
        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        return entities
            .OrderBy(entity => entity.Name)
            .Select(entity => ExerciseSeedJsonDto.FromExercise(entity, equipment))
            .ToList();
    }
}
