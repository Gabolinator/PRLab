using PRLab.API.DTO.Management.Equipment;
using PRLab.Application.Features.Equipment;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class EquipmentImportMapper
{
    public static partial PreviewEquipmentImportQuery ToPreviewQuery(EquipmentImportPreviewDTO payload);
    public static partial ExecuteEquipmentImportCommand ToExecuteCommand(EquipmentImportExecuteDTO payload);
    public static partial EquipmentImportPreviewResultDTO ToPreviewResult(EquipmentImportPreviewResult result);
    public static partial EquipmentImportBatchResultDTO ToBatchResult(EquipmentImportBatchResult result);
}
