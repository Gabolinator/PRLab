using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;

namespace PRLab.Management.Web.Store.Equipment;

public sealed class EquipmentEffects : IDisposable
{
    private readonly IManagementEquipmentClient equipmentClient;
    private readonly IState<EquipmentState> equipmentState;
    private readonly IAppLogger logger;
    private readonly CancellationTokenSource cancellationTokenSource = new();
    private Guid? lastStartedRequestId;

    public EquipmentEffects(
        IManagementEquipmentClient equipmentClient,
        IState<EquipmentState> equipmentState,
        IAppLogger logger)
    {
        this.equipmentClient = equipmentClient;
        this.equipmentState = equipmentState;
        this.logger = logger;
    }

    [EffectMethod]
    public async Task HandleLoadEquipmentAsync(LoadEquipmentAction action, IDispatcher dispatcher)
    {
        var loadingState = equipmentState.Value.EquipmentLoadingState;
        if (!loadingState.IsActiveRequest(action.RequestId) || lastStartedRequestId == action.RequestId)
        {
            return;
        }

        lastStartedRequestId = action.RequestId;
        var ct = cancellationTokenSource.Token;

        try
        {
            var equipments = await equipmentClient.GetAllEquipmentsAsync(ct);
            ct.ThrowIfCancellationRequested();
            dispatcher.Dispatch(new LoadEquipmentSuccessAction(action.RequestId, [..equipments]));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(nameof(EquipmentEffects), exception.ToString());
            if (!ct.IsCancellationRequested)
            {
                dispatcher.Dispatch(new LoadEquipmentFailureAction(
                    action.RequestId,
                    "Unable to load equipment from the Management API. Check that the backend is running and try refreshing."));
            }
        }
    }

    public void Dispose()
    {
        cancellationTokenSource.Cancel();
        cancellationTokenSource.Dispose();
    }
}
