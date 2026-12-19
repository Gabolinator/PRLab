using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

public sealed class EquipmentVisibilityEffects(
    IManagementVisibilityClient visibilityClient,
    IState<EquipmentState> equipmentState,
    IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<Guid> requestTracker = new();

    private readonly EffectRequestExecutor requestExecutor =
        new(logger, nameof(EquipmentVisibilityEffects));

    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Equipment);

    [EffectMethod]
    public Task HandleChangeVisibilityAsync(
        ChangeEquipmentVisibilityAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                action.EquipmentId,
                action.RequestId,
                id => equipmentState.Value.VisibilityOperations
                    .GetValueOrDefault(action.EquipmentId)?
                    .LoadingState.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => visibilityClient.SetVisibilityAsync(
                EntityType.Equipment,
                action.EquipmentId,
                new VisibilityPutDTO
                {
                    VisibilityScope = action.Visibility
                },
                ct),
            onSuccess: () =>
                dispatcher.Dispatch(new ChangeEquipmentVisibilitySuccessAction(
                    action.RequestId,
                    action.EquipmentId,
                    action.Visibility)),
            onFailure: exception =>
                dispatcher.Dispatch(new ChangeEquipmentVisibilityFailureAction(
                    action.RequestId,
                    action.EquipmentId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Visibility))));
    }

    public void Dispose() => requestTracker.Dispose();
}