using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Export.Exporter;

public sealed class EquipmentJsonDataExporter(PRLabPgDBContext db)
    : BaseJsonSeedDataExporter<EquipmentSeedJsonDto>, IEquipmentSeedExporter
{
    public override EntityType Entity => EntityType.Equipment;

    public string ExportJson(IReadOnlyCollection<Equipment> equipments) => Serialize(CreateSeedDtos(equipments));

    protected override async Task<IReadOnlyList<EquipmentSeedJsonDto>> CreateSeedDtosAsync(CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct, includeAliases: true);
        return CreateSeedDtos(catalog.GetAll());
    }

    private static IReadOnlyList<EquipmentSeedJsonDto> CreateSeedDtos(IEnumerable<Equipment> equipments) =>
        equipments
            .OrderBy(equipment => equipment.Name)
            .Select(EquipmentSeedJsonDto.FromEquipment)
            .ToList();
}
