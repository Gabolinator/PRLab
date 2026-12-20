using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Movement;

public sealed class MovementEffects : IDisposable
{
    public MovementEffects(
        IManagementMovementsClient movementClient,
        IState<MovementState> movementState,
        IAppLogger logger)
    {
        this.movementClient = movementClient;
        this.movementState = movementState;
        this.logger = logger;
        requestExecutor = new EffectRequestExecutor(
            this.logger,
            nameof(MovementEffects));
    }
    
    private readonly IManagementMovementsClient movementClient;
    private readonly IState<MovementState> movementState;
    private readonly IAppLogger logger;
    private readonly EffectRequestTracker<CrudOperation> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor;
    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Movement);
    
    [EffectMethod]
    public Task HandleDeleteMovementAsync(
        DeleteMovementAction action,
        IDispatcher dispatcher)
    {
        
        if (!requestTracker.TryStart(
                action.RequestId,
                id => movementState.Value.DeletionOperations.GetValueOrDefault(action.MovementId)?.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => movementClient.DeleteMovementAsync(action.MovementId, ct),
            onSuccess: () => dispatcher.Dispatch(new DeleteMovementSuccessAction(action.RequestId, action.MovementId)),
            onFailure: exception => dispatcher.Dispatch(new DeleteMovementFailureAction(action.RequestId,
                action.MovementId, ApiErrorHandler.Handle(exception, errorContexts.Deletion))));
    }

    [EffectMethod]
    public Task HandleLoadMovementAsync(
        LoadMovementAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Load,
                action.RequestId,
                movementState.Value.ListLoadingState.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => movementClient.GetAllMovementsAsync(null, ct),
            onSuccess: movements =>
                dispatcher.Dispatch(new LoadMovementSuccessAction(action.RequestId, [..movements])),
            onFailure: exception =>
                dispatcher.Dispatch(new LoadMovementFailureAction(action.RequestId, ApiErrorHandler.Handle(exception, errorContexts.List))));
    }

    [EffectMethod]
    public Task HandleLoadMovementDetailsAsync(
        LoadMovementDetailsAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.LoadDetails,
                action.RequestId,
                id => movementState.Value.DetailsLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: async ct =>
            {
                var movement = await movementClient.GetMovementAsync(action.MovementId, null, ct);

                if (movement.Id != action.MovementId)
                {
                    throw new InvalidOperationException(
                        "Movement category details response did not match the requested identifier.");
                }

                return movement;
            },
            onSuccess: movement =>
                dispatcher.Dispatch(
                    new LoadMovementDetailsSuccessAction(
                        action.RequestId,
                        movement)),
            onFailure: exception =>
                dispatcher.Dispatch(
                    new LoadMovementDetailsFailureAction(
                        action.RequestId,
                        ApiErrorHandler.Handle(
                            exception,
                            errorContexts.Details))));
    }

    [EffectMethod]
    public Task HandleCreateMovementAsync(
        CreateMovementAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => movementClient.CreateMovementAsync(action.Movement, ct),
            dispatcher);

    [EffectMethod]
    public Task HandleUpdateMovementAsync(
        UpdateMovementAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => movementClient.UpdateMovementAsync(
                action.MovementId, action.Movement, ct),
            dispatcher);

    private Task SubmitAsync(
        Guid requestId,
        Func<CancellationToken, Task<MovementGetDTO>> submit,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Submission,
                requestId,
                id => movementState.Value.SubmissionLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: submit,
            onSuccess: movement =>
                dispatcher.Dispatch(new MovementSubmissionSuccessAction(
                    requestId,
                    movement)),
            onFailure: exception =>
                dispatcher.Dispatch(new MovementSubmissionFailureAction(
                    requestId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Submission))));
    }
    
    public void Dispose() => requestTracker.Dispose();
}


