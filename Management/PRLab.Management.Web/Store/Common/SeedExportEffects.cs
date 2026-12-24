using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Common;

public sealed record ExportSeedAction(
    Guid RequestId,
    EntityType EntityType,
    IReadOnlyCollection<Guid> EntityIds,
    string EntityName,
    string SearchSubject,
    CancellationToken CancellationToken);

public sealed class SeedExportEffects(
    IManagementEquipmentClient equipment,
    IManagementMovementCategoriesClient movementCategories,
    IManagementMusclesClient muscles,
    IManagementMovementsClient movements,
    IManagementExercisesClient exercises,
    IManagementWorkoutsClient workouts,
    IAppLogger logger)
{
    [EffectMethod]
    public Task ExportAsync(ExportSeedAction action, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(SeedExportEffects)).ExecuteAsync(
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
                    NotFoundMessage = string.Format(ManagementLabels.Export.Unavailable, action.EntityName),
                    UnexpectedFailureMessage = string.Format(ManagementLabels.Export.Failed, action.SearchSubject)
                }))));

    private Task<FileResponse> RequestFileAsync(ExportSeedAction action, CancellationToken ct)
    {
        var ids = action.EntityIds.ToArray();
        var request = new EntitySeedExportDTO { EntityIds = ids };
        return action.EntityType switch
        {
            EntityType.Equipment => equipment.ExportEquipmentSeedAsync(new EquipmentSeedExportDTO { EquipmentIds = ids }, ct),
            EntityType.MovementCategory => movementCategories.ExportMovementCategorySeedAsync(request, ct),
            EntityType.Muscle => muscles.ExportMuscleSeedAsync(request, ct),
            EntityType.Movement => movements.ExportMovementSeedAsync(request, ct),
            EntityType.Exercise => exercises.ExportExerciseSeedAsync(request, ct),
            EntityType.Workout => workouts.ExportWorkoutSeedAsync(request, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(action.EntityType))
        };
    }
}
