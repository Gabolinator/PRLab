using PRLab.ApiClient.Management;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(UseDeepCloning = true, RequiredMappingStrategy = RequiredMappingStrategy.Both)]
public static partial class EquipmentMapper
{
    public static EquipmentGetDTO WithVisibility(EquipmentGetDTO equipment, VisibilityScope visibility)
    {
        var copy = Copy(equipment);
        copy.Descriptor = equipment.Descriptor;
        copy.Aliases = equipment.Aliases;
        copy.SupportedConfigurationTypes = [..equipment.SupportedConfigurationTypes ?? []];
        copy.Visibility = visibility;
        return copy;
    }

    [MapperIgnoreSource(nameof(EquipmentGetDTO.Descriptor))]
    [MapperIgnoreTarget(nameof(EquipmentGetDTO.Descriptor))]
    [MapperIgnoreSource(nameof(EquipmentGetDTO.Aliases))]
    [MapperIgnoreTarget(nameof(EquipmentGetDTO.Aliases))]
    [MapperIgnoreSource(nameof(EquipmentGetDTO.SupportedConfigurationTypes))]
    [MapperIgnoreTarget(nameof(EquipmentGetDTO.SupportedConfigurationTypes))]
    private static partial EquipmentGetDTO Copy(EquipmentGetDTO equipment);
}
