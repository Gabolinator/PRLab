using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos.Movement;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class MovementJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonEntityDataExporter<Movement, MovementImportJsonDto>
{
    public override EntityType Entity => EntityType.Movement;

    protected override async Task<IReadOnlyCollection<Movement>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateMovementCatalog(db, ct, includeAliases: true);
        return catalog.GetAll();
    }

    protected override Task<IReadOnlyList<MovementImportJsonDto>> CreateImportDtosAsync(IReadOnlyCollection<Movement> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MovementImportJsonDto>>(entities
            .OrderBy(entity => entity.Name)
            .Select(MovementImportJsonDto.FromMovement)
            .ToList());
}
