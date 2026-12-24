using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Workout;

public sealed class WorkoutEffects : IDisposable
{
    public WorkoutEffects(
        IManagementWorkoutsClient workoutClient,
        IState<WorkoutState> workoutState,
        IAppLogger logger)
    {
        this.WorkoutClient = workoutClient;
        this.WorkoutState = workoutState;
        this.logger = logger;
        requestExecutor = new EffectRequestExecutor(
            this.logger,
            nameof(WorkoutEffects));
    }
    
    private readonly IManagementWorkoutsClient WorkoutClient;
    private readonly IState<WorkoutState> WorkoutState;
    private readonly IAppLogger logger;
    private readonly EffectRequestTracker<CrudOperation> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor;
    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Workout);
    
    [EffectMethod]
    public Task HandleDeleteWorkoutAsync(
        DeleteWorkoutAction action,
        IDispatcher dispatcher)
    {
        
        if (!requestTracker.TryStart(
                action.RequestId,
                id => WorkoutState.Value.DeletionOperations.GetValueOrDefault(action.WorkoutId)?.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => WorkoutClient.DeleteWorkoutAsync(action.WorkoutId, ct),
            onSuccess: () => dispatcher.Dispatch(new DeleteWorkoutSuccessAction(action.RequestId, action.WorkoutId)),
            onFailure: exception => dispatcher.Dispatch(new DeleteWorkoutFailureAction(action.RequestId,
                action.WorkoutId, ApiErrorHandler.Handle(exception, errorContexts.Deletion))));
    }

    [EffectMethod]
    public Task HandleLoadWorkoutAsync(
        LoadWorkoutAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Load,
                action.RequestId,
                WorkoutState.Value.ListLoadingState.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => WorkoutClient.GetWorkoutsAsync(null, ct),
            onSuccess: workouts =>
                dispatcher.Dispatch(new LoadWorkoutSuccessAction(action.RequestId, [..workouts])),
            onFailure: exception =>
                dispatcher.Dispatch(new LoadWorkoutFailureAction(action.RequestId, ApiErrorHandler.Handle(exception, errorContexts.List))));
    }

    [EffectMethod]
    public Task HandleLoadWorkoutDetailsAsync(
        LoadWorkoutDetailsAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.LoadDetails,
                action.RequestId,
                id => WorkoutState.Value.DetailsLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: async ct =>
            {
                var Workout = await WorkoutClient.GetWorkoutAsync(action.WorkoutId, null, ct);

                if (Workout.Id != action.WorkoutId)
                {
                    throw new InvalidOperationException(
                        "Workout details response did not match the requested identifier.");
                }

                return Workout;
            },
            onSuccess: Workout =>
                dispatcher.Dispatch(
                    new LoadWorkoutDetailsSuccessAction(
                        action.RequestId,
                        Workout)),
            onFailure: exception =>
                dispatcher.Dispatch(
                    new LoadWorkoutDetailsFailureAction(
                        action.RequestId,
                        ApiErrorHandler.Handle(
                            exception,
                            errorContexts.Details))));
    }

    [EffectMethod]
    public Task HandleCreateWorkoutAsync(
        CreateWorkoutAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => WorkoutClient.CreateWorkoutAsync(action.Workout, ct),
            dispatcher);

    [EffectMethod]
    public Task HandleUpdateWorkoutAsync(
        UpdateWorkoutAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => WorkoutClient.UpdateWorkoutAsync(
                action.WorkoutId, action.Workout, ct),
            dispatcher);

    private Task SubmitAsync(
        Guid requestId,
        Func<CancellationToken, Task<WorkoutGetDTO>> submit,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Submission,
                requestId,
                id => WorkoutState.Value.SubmissionLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: submit,
            onSuccess: Workout =>
                dispatcher.Dispatch(new WorkoutSubmissionSuccessAction(
                    requestId,
                    Workout)),
            onFailure: exception =>
                dispatcher.Dispatch(new WorkoutSubmissionFailureAction(
                    requestId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Submission))));
    }
    
    public void Dispose() => requestTracker.Dispose();
}


