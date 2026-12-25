using PRLab.API.DTO.Management.Muscle;
using PRLab.Application.Features.Muscle;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class MuscleImportMapper
{
    public static partial PreviewMuscleImportQuery ToPreviewQuery(MuscleImportPreviewDTO payload);
    public static partial ExecuteMuscleImportCommand ToExecuteCommand(MuscleImportExecuteDTO payload);
    public static partial MuscleImportPreviewResultDTO ToPreviewResult(MuscleImportPreviewResult result);
    public static partial MuscleImportBatchResultDTO ToBatchResult(MuscleImportBatchResult result);
}
