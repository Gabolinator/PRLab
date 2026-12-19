using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Management.Description;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
public static partial class EquipmentUpdateMapper
{
    public static EquipmentUpdate ToUpdate(EquipmentPutDTO payload, User? currentUser)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return MapUpdate(payload, currentUser);
    }

    // Equipment PUT has no field for changing supported configuration types.
    [MapperIgnoreTarget(nameof(EquipmentUpdate.SupportedConfigurationTypes))]
    [MapProperty(nameof(EquipmentPutDTO.Description), nameof(EquipmentUpdate.DescriptionUpdate), Use = nameof(MapOptionalDescription))]
    private static partial EquipmentUpdate MapUpdate(EquipmentPutDTO payload, User? updatedBy);

    private static DescriptionUpdate? MapOptionalDescription(DescriptionPutDTO? description) =>
        description is null ? null : DescriptionUpdateMapper.ToUpdate(description);
}
