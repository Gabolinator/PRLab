using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Value.Update;

public sealed record EquipmentUpdate()
{
    public string? Name { get; init; }

    public DescriptionUpdate? DescriptionUpdate { get; init; }

    public IReadOnlyCollection<EquipmentConfigurationType>? SupportedConfigurationTypes { get; init; }

    public IReadOnlyCollection<string>? Aliases { get; init; }
    
    public User? UpdatedBy { get; init; }

    public static EquipmentUpdate FromEquipment(Equipment equipment, LocalizationHelper.Language? language ,User? updatedBy)
        => new()
        {
            // Seed updates merge aliases separately to preserve existing relations.
            Name = equipment.Name,
            SupportedConfigurationTypes = equipment.SupportedConfigurationTypes,
            DescriptionUpdate = DescriptionUpdate.FromDescription(equipment.Description, language ,updatedBy),
            UpdatedBy = updatedBy
        };
    
}
