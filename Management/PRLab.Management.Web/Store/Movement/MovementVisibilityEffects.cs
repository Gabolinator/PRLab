using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Movement;

public sealed class MovementVisibilityEffects(
    IManagementVisibilityClient visibilityClient,
    IState<MovementState> movementState,
    IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<Guid> requestTracker = new();

    private readonly EffectRequestExecutor requestExecutor =
        new(logger, nameof(MovementVisibilityEffects));

    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Movement);

    [EffectMethod]
    public Task HandleChangeVisibilityAsync(
        ChangeMovementVisibilityAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                action.MovementId,
                action.RequestId,
                id => movementState.Value.IsVisibilityRequestActive(action.MovementId, id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => visibilityClient.SetVisibilityAsync(
                EntityType.Movement,
                action.MovementId,
                new VisibilityPutDTO
                {
                    VisibilityScope = action.Visibility
                },
                ct),
            onSuccess: () =>
                dispatcher.Dispatch(new ChangeMovementVisibilitySuccessAction(
                    action.RequestId,
                    action.MovementId,
                    action.Visibility)),
            onFailure: exception =>
                dispatcher.Dispatch(new ChangeMovementVisibilityFailureAction(
                    action.RequestId,
                    action.MovementId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Visibility))));
    }

    public void Dispose() => requestTracker.Dispose();
}
