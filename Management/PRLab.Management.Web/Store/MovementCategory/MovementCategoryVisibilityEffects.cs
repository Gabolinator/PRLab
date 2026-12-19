using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

public sealed class MovementCategoryVisibilityEffects(
    IManagementVisibilityClient visibilityClient,
    IState<MovementCategoryState> movementCategoryState,
    IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<Guid> requestTracker = new();

    private readonly EffectRequestExecutor requestExecutor =
        new(logger, nameof(MovementCategoryVisibilityEffects));

    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.MovementCategory);

    [EffectMethod]
    public Task HandleChangeVisibilityAsync(
        ChangeMovementCategoryVisibilityAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                action.MovementCategoryId,
                action.RequestId,
                id => movementCategoryState.Value.VisibilityOperations
                    .GetValueOrDefault(action.MovementCategoryId)?
                    .LoadingState.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => visibilityClient.SetVisibilityAsync(
                EntityType.MovementCategory,
                action.MovementCategoryId,
                new VisibilityPutDTO
                {
                    VisibilityScope = action.Visibility
                },
                ct),
            onSuccess: () =>
                dispatcher.Dispatch(new ChangeMovementCategoryVisibilitySuccessAction(
                    action.RequestId,
                    action.MovementCategoryId,
                    action.Visibility)),
            onFailure: exception =>
                dispatcher.Dispatch(new ChangeMovementCategoryVisibilityFailureAction(
                    action.RequestId,
                    action.MovementCategoryId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Visibility))));
    }

    public void Dispose() => requestTracker.Dispose();
}
