using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Shared.Equipment;

public record EquipmentSummaryDTO(
    EquipmentId Id,
    string Name);