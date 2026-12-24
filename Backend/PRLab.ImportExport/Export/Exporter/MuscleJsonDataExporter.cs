using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Muscle;

namespace PRLab.ImportExport.Export.Exporter;

public class MuscleJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<MuscleSeedJsonDto>
{
    public override EntityType Entity => EntityType.Muscle;
    protected override async Task<IReadOnlyList<MuscleSeedJsonDto>> CreateSeedDtosAsync(CancellationToken ct)
    {
        var muscleCatalog = await SeedCatalogBuilder.CreateMuscleCatalog(db, ct, includeAliases: true);

        return muscleCatalog
            .GetAll()
            .OrderBy(muscle => muscle.Name)
            .Select(MuscleSeedJsonDto.FromMuscle)
            .ToList();
    }
}