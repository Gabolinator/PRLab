using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Shared.Equipment;
using PRLab.Domain.Model.Entity;

namespace PRLab.API.Mapper.Shared;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class EquipmentSummaryMapper
{
    public static partial EquipmentSummaryDTO ToSummaryDTO(Equipment equipment);
}
