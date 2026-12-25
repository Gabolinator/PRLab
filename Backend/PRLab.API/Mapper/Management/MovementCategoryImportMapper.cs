using PRLab.API.DTO.Management.MovementCategory;
using PRLab.Application.Features.MovementCategory;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class MovementCategoryImportMapper
{
    public static partial PreviewMovementCategoryImportQuery ToPreviewQuery(MovementCategoryImportPreviewDTO payload);
    public static partial ExecuteMovementCategoryImportCommand ToExecuteCommand(MovementCategoryImportExecuteDTO payload);
    public static partial MovementCategoryImportPreviewResultDTO ToPreviewResult(MovementCategoryImportPreviewResult result);
    public static partial MovementCategoryImportBatchResultDTO ToBatchResult(MovementCategoryImportBatchResult result);
}
