using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;


public sealed class EquipmentEffects : IDisposable
{
    public EquipmentEffects(
        IManagementEquipmentClient equipmentClient,
        IState<EquipmentState> equipmentState,
        IAppLogger logger)
    {
        this.equipmentClient = equipmentClient;
        this.equipmentState = equipmentState;
        this.logger = logger;
        requestExecutor = new EffectRequestExecutor(
            this.logger,
            nameof(EquipmentEffects));
    }
    
    private readonly IManagementEquipmentClient equipmentClient;
    private readonly IState<EquipmentState> equipmentState;
    private readonly IAppLogger logger;
    private readonly EffectRequestTracker<CrudOperation> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor;
    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Equipment);

    [EffectMethod]
    public Task HandleDeleteEquipmentAsync(
        DeleteEquipmentAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                action.RequestId,
                id => equipmentState.Value.DeletionOperations
                    .GetValueOrDefault(action.EquipmentId)?
                    .IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => equipmentClient.DeleteEquipmentAsync(
                action.EquipmentId, ct),
            onSuccess: () =>
                dispatcher.Dispatch(new DeleteEquipmentSuccessAction(
                    action.RequestId,
                    action.EquipmentId)),
            onFailure: exception =>
                dispatcher.Dispatch(new DeleteEquipmentFailureAction(
                    action.RequestId,
                    action.EquipmentId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Deletion))));
    }

    [EffectMethod]
    public Task HandleLoadEquipmentAsync(
        LoadEquipmentAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Load,
                action.RequestId,
                equipmentState.Value.EquipmentLoadingState.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => equipmentClient.GetAllEquipmentsAsync(ct),
            onSuccess: equipments =>
                dispatcher.Dispatch(new LoadEquipmentSuccessAction(action.RequestId, [..equipments])),
            onFailure: exception =>
                dispatcher.Dispatch(new LoadEquipmentFailureAction(action.RequestId, ApiErrorHandler.Handle(exception, errorContexts.List))));
    }

    [EffectMethod]
    public Task HandleLoadEquipmentDetailsAsync(
        LoadEquipmentDetailsAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.LoadDetails,
                action.RequestId,
                id => equipmentState.Value.EquipmentDetailsLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: async ct =>
            {
                var equipment = await equipmentClient.GetEquipmentAsync(
                    action.EquipmentId, ct);

                if (equipment.Id != action.EquipmentId)
                {
                    throw new InvalidOperationException(
                        "Equipment details response did not match the requested identifier.");
                }

                return equipment;
            },
            onSuccess: equipment =>
                dispatcher.Dispatch(
                    new LoadEquipmentDetailsSuccessAction(
                        action.RequestId,
                        equipment)),
            onFailure: exception =>
                dispatcher.Dispatch(
                    new LoadEquipmentDetailsFailureAction(
                        action.RequestId,
                        ApiErrorHandler.Handle(
                            exception,
                            errorContexts.Details))));
    }

    [EffectMethod]
    public Task HandleCreateEquipmentAsync(
        CreateEquipmentAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => equipmentClient.PostEquipmentAsync(action.Equipment, ct),
            dispatcher);

    [EffectMethod]
    public Task HandleUpdateEquipmentAsync(
        UpdateEquipmentAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => equipmentClient.PutEquipmentAsync(
                action.EquipmentId, action.Equipment, ct),
            dispatcher);

    private Task SubmitAsync(
        Guid requestId,
        Func<CancellationToken, Task<EquipmentGetDTO>> submit,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Submission,
                requestId,
                id => equipmentState.Value.EquipmentSubmissionState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: submit,
            onSuccess: equipment =>
                dispatcher.Dispatch(new EquipmentSubmissionSuccessAction(
                    requestId,
                    equipment)),
            onFailure: exception =>
                dispatcher.Dispatch(new EquipmentSubmissionFailureAction(
                    requestId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Submission))));
    }
    
    public void Dispose() => requestTracker.Dispose();
}
