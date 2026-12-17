using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.Domain.Model.Value;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Shared;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class EquipmentConfigurationMapper
{
    public static partial EquipmentConfigurationDTO ToGetDTO(EquipmentConfiguration configuration);
}
