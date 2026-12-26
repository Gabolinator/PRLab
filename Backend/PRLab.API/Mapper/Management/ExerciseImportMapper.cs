using PRLab.API.DTO.Management.Exercise;
using PRLab.Application.Features.Exercise;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ExerciseImportMapper
{
    public static partial PreviewExerciseImportQuery ToPreviewQuery(ExerciseImportPreviewDTO payload);
    public static partial ExecuteExerciseImportCommand ToExecuteCommand(ExerciseImportExecuteDTO payload);
    public static partial ExerciseImportPreviewResultDTO ToPreviewResult(ExerciseImportPreviewResult result);
    public static partial ExerciseImportBatchResultDTO ToBatchResult(ExerciseImportBatchResult result);
}
