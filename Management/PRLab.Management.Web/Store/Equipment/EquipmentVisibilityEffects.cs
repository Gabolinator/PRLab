using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;

namespace PRLab.Management.Web.Store.Equipment;

public sealed class EquipmentVisibilityEffects(
    IManagementVisibilityClient visibilityClient,
    IState<EquipmentState> equipmentState,
    IAppLogger logger) : IDisposable
{
    private readonly CancellationTokenSource cancellationTokenSource = new();
    private readonly Dictionary<Guid, Guid> lastStartedRequests = [];

    [EffectMethod]
    public async Task HandleChangeVisibilityAsync(ChangeEquipmentVisibilityAction action, IDispatcher dispatcher)
    {
        lock (lastStartedRequests)
        {
            if (equipmentState.Value.VisibilityOperations.GetValueOrDefault(action.EquipmentId)?.LoadingState.IsActiveRequest(action.RequestId) != true ||
                lastStartedRequests.GetValueOrDefault(action.EquipmentId) == action.RequestId)
            {
                return;
            }

            lastStartedRequests[action.EquipmentId] = action.RequestId;
        }

        var ct = cancellationTokenSource.Token;
        try
        {
            await visibilityClient.SetVisibilityAsync(EntityType.Equipment, action.EquipmentId,
                new VisibilityPutDTO { VisibilityScope = action.Visibility }, ct);
            ct.ThrowIfCancellationRequested();
            dispatcher.Dispatch(new ChangeEquipmentVisibilitySuccessAction(action.RequestId, action.EquipmentId, action.Visibility));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(nameof(EquipmentVisibilityEffects), exception.ToString());
            if (!ct.IsCancellationRequested)
            {
                var error = ApiErrorHandler.Handle(exception, EquipmentErrorContexts.Visibility);
                dispatcher.Dispatch(new ChangeEquipmentVisibilityFailureAction(action.RequestId, action.EquipmentId, error));
            }
        }
    }

    public void Dispose()
    {
        cancellationTokenSource.Cancel();
        cancellationTokenSource.Dispose();
    }
}
