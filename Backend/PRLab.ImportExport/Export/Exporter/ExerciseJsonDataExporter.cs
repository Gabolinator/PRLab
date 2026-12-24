using PRLab.Application.Interface.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.Export.Exporter;

public class ExerciseJsonDataExporter(
    PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<ExerciseSeedJsonDto>
{
    public override EntityType Entity => EntityType.Exercise;

    protected override async Task<IReadOnlyList<ExerciseSeedJsonDto>> CreateSeedDtosAsync(
        CancellationToken ct)
    {
        var exerciseCatalog = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct, includeAliases: true);

        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        return exerciseCatalog
            .GetAll()
            .OrderBy(exercise => exercise.Name)
            .Select(exercise => ExerciseSeedJsonDto.FromExercise(exercise, equipment))
            .ToList();
    }
}
