using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Exercise;

public sealed class ExerciseEffects : IDisposable
{
    public ExerciseEffects(
        IManagementExercisesClient exerciseClient,
        IState<ExerciseState> exerciseState,
        IAppLogger logger)
    {
        this.exerciseClient = exerciseClient;
        this.exerciseState = exerciseState;
        this.logger = logger;
        requestExecutor = new EffectRequestExecutor(
            this.logger,
            nameof(ExerciseEffects));
    }
    
    private readonly IManagementExercisesClient exerciseClient;
    private readonly IState<ExerciseState> exerciseState;
    private readonly IAppLogger logger;
    private readonly EffectRequestTracker<CrudOperation> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor;
    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Exercise);
    
    [EffectMethod]
    public Task HandleDeleteExerciseAsync(
        DeleteExerciseAction action,
        IDispatcher dispatcher)
    {
        
        if (!requestTracker.TryStart(
                action.RequestId,
                id => exerciseState.Value.DeletionOperations.GetValueOrDefault(action.ExerciseId)?.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => exerciseClient.DeleteExerciseAsync(action.ExerciseId, ct),
            onSuccess: () => dispatcher.Dispatch(new DeleteExerciseSuccessAction(action.RequestId, action.ExerciseId)),
            onFailure: exception => dispatcher.Dispatch(new DeleteExerciseFailureAction(action.RequestId,
                action.ExerciseId, ApiErrorHandler.Handle(exception, errorContexts.Deletion))));
    }

    [EffectMethod]
    public Task HandleLoadExerciseAsync(
        LoadExerciseAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Load,
                action.RequestId,
                exerciseState.Value.ListLoadingState.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => exerciseClient.GetAllExercisesAsync(null, ct),
            onSuccess: exercises =>
                dispatcher.Dispatch(new LoadExerciseSuccessAction(action.RequestId, [..exercises])),
            onFailure: exception =>
                dispatcher.Dispatch(new LoadExerciseFailureAction(action.RequestId, ApiErrorHandler.Handle(exception, errorContexts.List))));
    }

    [EffectMethod]
    public Task HandleLoadExerciseDetailsAsync(
        LoadExerciseDetailsAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.LoadDetails,
                action.RequestId,
                id => exerciseState.Value.DetailsLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: async ct =>
            {
                var exercise = await exerciseClient.GetExerciseAsync(action.ExerciseId, null, ct);

                if (exercise.Id != action.ExerciseId)
                {
                    throw new InvalidOperationException(
                        "Exercise details response did not match the requested identifier.");
                }

                return exercise;
            },
            onSuccess: exercise =>
                dispatcher.Dispatch(
                    new LoadExerciseDetailsSuccessAction(
                        action.RequestId,
                        exercise)),
            onFailure: exception =>
                dispatcher.Dispatch(
                    new LoadExerciseDetailsFailureAction(
                        action.RequestId,
                        ApiErrorHandler.Handle(
                            exception,
                            errorContexts.Details))));
    }

    [EffectMethod]
    public Task HandleCreateExerciseAsync(
        CreateExerciseAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => exerciseClient.CreateExerciseAsync(action.Exercise, ct),
            dispatcher);

    [EffectMethod]
    public Task HandleUpdateExerciseAsync(
        UpdateExerciseAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => exerciseClient.UpdateExerciseAsync(
                action.ExerciseId, action.Exercise, ct),
            dispatcher);

    private Task SubmitAsync(
        Guid requestId,
        Func<CancellationToken, Task<ExerciseGetDTO>> submit,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Submission,
                requestId,
                id => exerciseState.Value.SubmissionLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: submit,
            onSuccess: exercise =>
                dispatcher.Dispatch(new ExerciseSubmissionSuccessAction(
                    requestId,
                    exercise)),
            onFailure: exception =>
                dispatcher.Dispatch(new ExerciseSubmissionFailureAction(
                    requestId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Submission))));
    }
    
    public void Dispose() => requestTracker.Dispose();
}


