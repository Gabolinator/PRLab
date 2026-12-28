using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Common;

public sealed record ExportImportOperation(
    Guid RequestId,
    EntityType EntityType,
    IReadOnlyCollection<Guid> EntityIds,
    string EntityName,
    string SearchSubject,
    CancellationToken CancellationToken, string? Format = null);

public sealed class EntityExportEffects(
    IManagementEquipmentClient equipment,
    IManagementMovementCategoriesClient movementCategories,
    IManagementMusclesClient muscles,
    IManagementMovementsClient movements,
    IManagementExercisesClient exercises,
    IManagementWorkoutsClient workouts,
    IAppLogger logger)
{
    [EffectMethod]
    public Task ExportAsync(ExportImportOperation action, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(EntityExportEffects)).ExecuteAsync(
            action.CancellationToken,
            execute: async ct =>
            {
                using var response = await RequestFileAsync(action, ct);
                using var buffer = new MemoryStream();
                await response.Stream.CopyToAsync(buffer, ct);
                return buffer.ToArray();
            },
            onSuccess: content => dispatcher.Dispatch(new ExportFileSuccessAction(action.RequestId, content)),
            onFailure: exception => dispatcher.Dispatch(new ExportFileFailureAction(action.RequestId,
                ApiErrorHandler.Handle(exception, new ApiErrorContext
                {
                    NotFoundMessage = string.Format(ManagementTexts.Export.Unavailable, action.EntityName),
                    UnexpectedFailureMessage = string.Format(ManagementTexts.Export.Failed, action.SearchSubject)
                }))));

    private Task<FileResponse> RequestFileAsync(ExportImportOperation action, CancellationToken ct)
    {
        var ids = action.EntityIds.ToArray();
        var request = new EntityExportDTO { EntityIds = ids, Format = action.Format };
        return action.EntityType switch
        {
            EntityType.Equipment => equipment.ExportEquipmentAsync(new EquipmentExportDTO { EquipmentIds = ids }, ct),
            EntityType.MovementCategory => movementCategories.ExportMovementCategoryAsync(request, ct),
            EntityType.Muscle => muscles.ExportMuscleAsync(request, ct),
            EntityType.Movement => movements.ExportMovementAsync(request, ct),
            EntityType.Exercise => exercises.ExportExerciseAsync(request, ct),
            EntityType.Workout => workouts.ExportWorkoutAsync(request, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(action.EntityType))
        };
    }
}
