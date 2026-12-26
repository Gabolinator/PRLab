using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.Muscle;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class MuscleJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonEntityDataExporter<Muscle, MuscleImportJsonDto>
{
    public override EntityType Entity => EntityType.Muscle;

    protected override async Task<IReadOnlyCollection<Muscle>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateMuscleCatalog(db, ct, includeAliases: true);
        return catalog.GetAll();
    }

    protected override Task<IReadOnlyList<MuscleImportJsonDto>> CreateImportDtosAsync(IReadOnlyCollection<Muscle> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MuscleImportJsonDto>>(entities
            .OrderBy(entity => entity.Name)
            .Select(MuscleImportJsonDto.FromMuscle)
            .ToList());
}
