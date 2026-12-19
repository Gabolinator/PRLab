using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

public sealed class MovementCategoryEffects : IDisposable
{
    public MovementCategoryEffects(
        IManagementMovementCategoriesClient movementCategoryClient,
        IState<MovementCategoryState> movementCategoryState,
        IAppLogger logger)
    {
        this.movementCategoryClient = movementCategoryClient;
        this.movementCategoryState = movementCategoryState;
        this.logger = logger;
        requestExecutor = new EffectRequestExecutor(
            this.logger,
            nameof(MovementCategoryEffects));
    }
    
    private readonly IManagementMovementCategoriesClient movementCategoryClient;
    private readonly IState<MovementCategoryState> movementCategoryState;
    private readonly IAppLogger logger;
    private readonly EffectRequestTracker<CrudOperation> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor;
    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.MovementCategory);
    
    [EffectMethod]
    public Task HandleDeleteMovementCategoryAsync(
        DeleteMovementCategoryAction action,
        IDispatcher dispatcher)
    {
        
        if (!requestTracker.TryStart(
                action.RequestId,
                id => movementCategoryState.Value.DeletionOperations.GetValueOrDefault(action.MovementCategoryId)?.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => movementCategoryClient.DeleteMovementCategoryAsync(action.MovementCategoryId, ct),
            onSuccess: () => dispatcher.Dispatch(new DeleteMovementCategorySuccessAction(action.RequestId, action.MovementCategoryId)),
            onFailure: exception => dispatcher.Dispatch(new DeleteMovementCategoryFailureAction(action.RequestId,
                action.MovementCategoryId, ApiErrorHandler.Handle(exception, errorContexts.Deletion))));
    }

    [EffectMethod]
    public Task HandleLoadMovementCategoryAsync(
        LoadMovementCategoryAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Load,
                action.RequestId,
                movementCategoryState.Value.MovementCategoryLoadingState.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => movementCategoryClient.GetAllMovementCategoriesAsync(null, null, ct),
            onSuccess: movementCategories =>
                dispatcher.Dispatch(new LoadMovementCategorySuccessAction(action.RequestId, [..movementCategories])),
            onFailure: exception =>
                dispatcher.Dispatch(new LoadMovementCategoryFailureAction(action.RequestId, ApiErrorHandler.Handle(exception, errorContexts.List))));
    }

    [EffectMethod]
    public Task HandleLoadMovementCategoryDetailsAsync(
        LoadMovementCategoryDetailsAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.LoadDetails,
                action.RequestId,
                id => movementCategoryState.Value.MovementCategoryDetailsLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: async ct =>
            {
                var movementCategory = await movementCategoryClient.GetMovementCategoryAsync(action.MovementCategoryId, null, ct);

                if (movementCategory.Id != action.MovementCategoryId)
                {
                    throw new InvalidOperationException(
                        "Movement category details response did not match the requested identifier.");
                }

                return movementCategory;
            },
            onSuccess: movementCategory =>
                dispatcher.Dispatch(
                    new LoadMovementCategoryDetailsSuccessAction(
                        action.RequestId,
                        movementCategory)),
            onFailure: exception =>
                dispatcher.Dispatch(
                    new LoadMovementCategoryDetailsFailureAction(
                        action.RequestId,
                        ApiErrorHandler.Handle(
                            exception,
                            errorContexts.Details))));
    }

    [EffectMethod]
    public Task HandleCreateMovementCategoryAsync(
        CreateMovementCategoryAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => movementCategoryClient.CreateMovementCategoryAsync(action.MovementCategory, ct),
            dispatcher);

    [EffectMethod]
    public Task HandleUpdateMovementCategoryAsync(
        UpdateMovementCategoryAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => movementCategoryClient.UpdateMovementCategoryAsync(
                action.MovementCategoryId, action.MovementCategory, ct),
            dispatcher);

    private Task SubmitAsync(
        Guid requestId,
        Func<CancellationToken, Task<MovementCategoryGetDTO>> submit,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Submission,
                requestId,
                id => movementCategoryState.Value.MovementCategorySubmissionState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: submit,
            onSuccess: movementCategory =>
                dispatcher.Dispatch(new MovementCategorySubmissionSuccessAction(
                    requestId,
                    movementCategory)),
            onFailure: exception =>
                dispatcher.Dispatch(new MovementCategorySubmissionFailureAction(
                    requestId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Submission))));
    }
    
    public void Dispose() => requestTracker.Dispose();
}


