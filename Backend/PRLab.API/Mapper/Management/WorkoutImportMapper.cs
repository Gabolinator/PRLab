using PRLab.API.DTO.Management.Workout;
using PRLab.Application.Features.Workout;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class WorkoutImportMapper
{
    public static partial PreviewWorkoutImportQuery ToPreviewQuery(WorkoutImportPreviewDTO payload);
    public static partial ExecuteWorkoutImportCommand ToExecuteCommand(WorkoutImportExecuteDTO payload);
    public static partial WorkoutImportPreviewResultDTO ToPreviewResult(WorkoutImportPreviewResult result);
    public static partial WorkoutImportBatchResultDTO ToBatchResult(WorkoutImportBatchResult result);
}
