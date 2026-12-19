using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;

namespace PRLab.Management.Web.Store.Equipment;

public sealed class EquipmentEffects : IDisposable
{
    private readonly IManagementEquipmentClient equipmentClient;
    private readonly IState<EquipmentState> equipmentState;
    private readonly IAppLogger logger;
    private readonly CancellationTokenSource cancellationTokenSource = new();
    private Guid? lastStartedRequestId;
    private Guid? lastStartedDetailsRequestId;
    private Guid? lastStartedSubmissionRequestId;
    private readonly HashSet<Guid> startedDeletionRequests = [];

    [EffectMethod]
    public async Task HandleDeleteEquipmentAsync(DeleteEquipmentAction action, IDispatcher dispatcher)
    {
        lock (startedDeletionRequests)
        {
            if (equipmentState.Value.DeletionOperations.GetValueOrDefault(action.EquipmentId)?.IsActiveRequest(action.RequestId) != true ||
                !startedDeletionRequests.Add(action.RequestId))
                return;
        }

        var ct = cancellationTokenSource.Token;
        try
        {
            await equipmentClient.DeleteEquipmentAsync(action.EquipmentId, ct);
            ct.ThrowIfCancellationRequested();
            dispatcher.Dispatch(new DeleteEquipmentSuccessAction(action.RequestId, action.EquipmentId));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception exception)
        {
            logger.LogError(nameof(EquipmentEffects), exception.ToString());
            if (!ct.IsCancellationRequested)
                dispatcher.Dispatch(new DeleteEquipmentFailureAction(action.RequestId, action.EquipmentId,
                    ApiErrorHandler.Handle(exception, EquipmentErrorContexts.Deletion)));
        }
    }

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
                var error = ApiErrorHandler.Handle(exception, EquipmentErrorContexts.List);
                dispatcher.Dispatch(new LoadEquipmentFailureAction(action.RequestId, error));
            }
        }
    }

    public void Dispose()
    {
        cancellationTokenSource.Cancel();
        cancellationTokenSource.Dispose();
    }

    [EffectMethod]
    public async Task HandleLoadEquipmentDetailsAsync(LoadEquipmentDetailsAction action, IDispatcher dispatcher)
    {
        if (!equipmentState.Value.EquipmentDetailsLoadingState.IsActiveRequest(action.RequestId) || lastStartedDetailsRequestId == action.RequestId)
        {
            return;
        }

        lastStartedDetailsRequestId = action.RequestId;
        var ct = cancellationTokenSource.Token;
        try
        {
            var equipment = await equipmentClient.GetEquipmentAsync(action.EquipmentId, ct);
            ct.ThrowIfCancellationRequested();
            if (equipment.Id != action.EquipmentId)
            {
                throw new InvalidOperationException("Equipment details response did not match the requested identifier.");
            }

            dispatcher.Dispatch(new LoadEquipmentDetailsSuccessAction(action.RequestId, equipment));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(nameof(EquipmentEffects), exception.ToString());
            if (!ct.IsCancellationRequested)
            {
                var error = ApiErrorHandler.Handle(exception, EquipmentErrorContexts.Details);
                dispatcher.Dispatch(new LoadEquipmentDetailsFailureAction(action.RequestId, error));
            }
        }
    }

    [EffectMethod]
    public Task HandleCreateEquipmentAsync(CreateEquipmentAction action, IDispatcher dispatcher) =>
        SubmitAsync(action.RequestId, ct => equipmentClient.PostEquipmentAsync(action.Equipment, ct), dispatcher);

    [EffectMethod]
    public Task HandleUpdateEquipmentAsync(UpdateEquipmentAction action, IDispatcher dispatcher) =>
        SubmitAsync(action.RequestId, ct => equipmentClient.PutEquipmentAsync(action.EquipmentId, action.Equipment, ct), dispatcher);

    private async Task SubmitAsync(Guid requestId, Func<CancellationToken, Task<EquipmentGetDTO>> submit, IDispatcher dispatcher)
    {
        if (!equipmentState.Value.EquipmentSubmissionState.IsActiveRequest(requestId) || lastStartedSubmissionRequestId == requestId)
        {
            return;
        }

        lastStartedSubmissionRequestId = requestId;
        var ct = cancellationTokenSource.Token;
        try
        {
            var equipment = await submit(ct);
            ct.ThrowIfCancellationRequested();
            dispatcher.Dispatch(new EquipmentSubmissionSuccessAction(requestId, equipment));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(nameof(EquipmentEffects), exception.ToString());
            if (!ct.IsCancellationRequested)
            {
                var error = ApiErrorHandler.Handle(exception, EquipmentErrorContexts.Submission);
                dispatcher.Dispatch(new EquipmentSubmissionFailureAction(requestId, error));
            }
        }
    }
}
