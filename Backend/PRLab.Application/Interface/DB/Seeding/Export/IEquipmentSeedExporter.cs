using PRLab.Domain.Model.Entity;

namespace PRLab.Application.Interface.DB.Seeding.Export;

public interface IEquipmentSeedExporter
{
    string SeedFileName { get; }
    string ExportJson(IReadOnlyCollection<Equipment> equipments);
}
