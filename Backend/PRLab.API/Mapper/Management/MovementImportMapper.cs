using PRLab.API.DTO.Management.Movement;
using PRLab.Application.Features.Movement;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class MovementImportMapper
{
    public static partial PreviewMovementImportQuery ToPreviewQuery(MovementImportPreviewDTO payload);
    public static partial ExecuteMovementImportCommand ToExecuteCommand(MovementImportExecuteDTO payload);
    public static partial MovementImportPreviewResultDTO ToPreviewResult(MovementImportPreviewResult result);
    public static partial MovementImportBatchResultDTO ToBatchResult(MovementImportBatchResult result);
}
