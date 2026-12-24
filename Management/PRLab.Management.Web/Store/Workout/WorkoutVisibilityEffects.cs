using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Workout;

public sealed class WorkoutVisibilityEffects(
    IManagementVisibilityClient visibilityClient,
    IState<WorkoutState> WorkoutState,
    IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<Guid> requestTracker = new();

    private readonly EffectRequestExecutor requestExecutor =
        new(logger, nameof(WorkoutVisibilityEffects));

    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Workout);

    [EffectMethod]
    public Task HandleChangeVisibilityAsync(
        ChangeWorkoutVisibilityAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                action.WorkoutId,
                action.RequestId,
                id => WorkoutState.Value.IsVisibilityRequestActive(action.WorkoutId, id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => visibilityClient.SetVisibilityAsync(
                EntityType.Workout,
                action.WorkoutId,
                new VisibilityPutDTO
                {
                    VisibilityScope = action.Visibility
                },
                ct),
            onSuccess: () =>
                dispatcher.Dispatch(new ChangeWorkoutVisibilitySuccessAction(
                    action.RequestId,
                    action.WorkoutId,
                    action.Visibility)),
            onFailure: exception =>
                dispatcher.Dispatch(new ChangeWorkoutVisibilityFailureAction(
                    action.RequestId,
                    action.WorkoutId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Visibility))));
    }

    public void Dispose() => requestTracker.Dispose();
}
