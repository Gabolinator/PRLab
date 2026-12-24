using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class MovementCategoryJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<MovementCategory, MovementCategorySeedJsonDto>
{
    public override EntityType Entity => EntityType.MovementCategory;

    protected override async Task<IReadOnlyCollection<MovementCategory>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateMovementCategoryCatalog(db, ct);
        return catalog.GetAll();
    }

    protected override Task<IReadOnlyList<MovementCategorySeedJsonDto>> CreateSeedDtosAsync(IReadOnlyCollection<MovementCategory> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MovementCategorySeedJsonDto>>(entities
            .OrderBy(entity => entity.Name)
            .Select(MovementCategorySeedJsonDto.FromMovementCategory)
            .ToList());
}
