using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class EquipmentJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonEntityDataExporter<Equipment, EquipmentImportJsonDto>
{
    public override EntityType Entity => EntityType.Equipment;

    protected override async Task<IReadOnlyCollection<Equipment>> LoadAllAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct, includeAliases: true);
        return catalog.GetAll();
    }

    protected override Task<IReadOnlyList<EquipmentImportJsonDto>> CreateImportDtosAsync(IReadOnlyCollection<Equipment> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EquipmentImportJsonDto>>(entities
            .OrderBy(entity => entity.Name)
            .Select(EquipmentImportJsonDto.FromEquipment)
            .ToList());
}
