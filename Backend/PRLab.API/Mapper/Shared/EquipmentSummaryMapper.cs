using PRLab.API.DTO.Shared.Equipment;
using PRLab.Domain.Model.Entity;

namespace PRLab.API.Mapper.Shared;

public static class EquipmentSummaryMapper
{
    public static EquipmentSummaryDTO ToSummaryDTO(Equipment equipment) =>
        new(equipment.Id, equipment.Name);
}
