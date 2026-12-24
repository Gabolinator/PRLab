using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class EquipmentJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<Equipment, EquipmentSeedJsonDto>
{
    public override EntityType Entity => EntityType.Equipment;

    protected override async Task<IReadOnlyCollection<Equipment>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct, includeAliases: true);
        return catalog.GetAll();
    }

    protected override Task<IReadOnlyList<EquipmentSeedJsonDto>> CreateSeedDtosAsync(IReadOnlyCollection<Equipment> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EquipmentSeedJsonDto>>(entities
            .OrderBy(entity => entity.Name)
            .Select(EquipmentSeedJsonDto.FromEquipment)
            .ToList());
}
