using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Exercise;

public sealed class ExerciseVisibilityEffects(
    IManagementVisibilityClient visibilityClient,
    IState<ExerciseState> exerciseState,
    IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<Guid> requestTracker = new();

    private readonly EffectRequestExecutor requestExecutor =
        new(logger, nameof(ExerciseVisibilityEffects));

    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Exercise);

    [EffectMethod]
    public Task HandleChangeVisibilityAsync(
        ChangeExerciseVisibilityAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                action.ExerciseId,
                action.RequestId,
                id => exerciseState.Value.IsVisibilityRequestActive(action.ExerciseId, id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => visibilityClient.SetVisibilityAsync(
                EntityType.Exercise,
                action.ExerciseId,
                new VisibilityPutDTO
                {
                    VisibilityScope = action.Visibility
                },
                ct),
            onSuccess: () =>
                dispatcher.Dispatch(new ChangeExerciseVisibilitySuccessAction(
                    action.RequestId,
                    action.ExerciseId,
                    action.Visibility)),
            onFailure: exception =>
                dispatcher.Dispatch(new ChangeExerciseVisibilityFailureAction(
                    action.RequestId,
                    action.ExerciseId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Visibility))));
    }

    public void Dispose() => requestTracker.Dispose();
}
