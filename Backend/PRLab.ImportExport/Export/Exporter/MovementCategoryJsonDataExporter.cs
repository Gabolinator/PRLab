using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class MovementCategoryJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonEntityDataExporter<MovementCategory, MovementCategoryImportJsonDto>
{
    public override EntityType Entity => EntityType.MovementCategory;

    protected override async Task<IReadOnlyCollection<MovementCategory>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateMovementCategoryCatalog(db, ct);
        return catalog.GetAll();
    }

    protected override Task<IReadOnlyList<MovementCategoryImportJsonDto>> CreateImportDtosAsync(IReadOnlyCollection<MovementCategory> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MovementCategoryImportJsonDto>>(entities
            .OrderBy(entity => entity.Name)
            .Select(MovementCategoryImportJsonDto.FromMovementCategory)
            .ToList());
}
