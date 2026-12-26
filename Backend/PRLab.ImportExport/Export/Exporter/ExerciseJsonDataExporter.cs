using PRLab.Domain.Model.Entity;
using PRLab.Application.Models.Import;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class ExerciseJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonEntityDataExporter<Exercise, ExerciseImportJsonDto>
{
    public override EntityType Entity => EntityType.Exercise;

    protected override async Task<IReadOnlyCollection<Exercise>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct, includeAliases: true);
        return catalog.GetAll();
    }

    protected override async Task<IReadOnlyList<ExerciseImportJsonDto>> CreateImportDtosAsync(IReadOnlyCollection<Exercise> entities, CancellationToken ct)
    {
        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        var references = new LoadReferenceCatalogs(await SeedCatalogBuilder.CreateExerciseCatalog(db, ct),
            await SeedCatalogBuilder.CreateMovementCatalog(db, ct));
        return entities
            .OrderBy(entity => entity.Name)
            .Select(entity => PortableLoadReferences.AddNames(ExerciseImportJsonDto.FromExercise(entity, equipment), references))
            .ToList();
    }
}
