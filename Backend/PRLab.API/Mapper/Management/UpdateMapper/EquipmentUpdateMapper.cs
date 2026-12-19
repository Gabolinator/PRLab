using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Management.Description;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
public static partial class EquipmentUpdateMapper
{
    public static UpdateEquipmentCommand ToUpdateCommand(EquipmentId equipmentId, EquipmentPutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return new UpdateEquipmentCommand(equipmentId, MapUpdate(payload));
    }

    // Equipment PUT has no field for changing supported configuration types.
    [MapperIgnoreTarget(nameof(EquipmentUpdate.SupportedConfigurationTypes))]
    [MapperIgnoreTarget(nameof(EquipmentUpdate.UpdatedBy))]
    [MapProperty(nameof(EquipmentPutDTO.Description), nameof(EquipmentUpdate.DescriptionUpdate), Use = nameof(MapOptionalDescription))]
    private static partial EquipmentUpdate MapUpdate(EquipmentPutDTO payload);

    private static DescriptionUpdate? MapOptionalDescription(DescriptionPutDTO? description) =>
        description is null ? null : DescriptionUpdateMapper.ToUpdate(description);
}
