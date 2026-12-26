namespace PRLab.API.DTO.Management.Equipment;

public sealed record EquipmentExportDTO(IReadOnlyCollection<Guid> EquipmentIds);
