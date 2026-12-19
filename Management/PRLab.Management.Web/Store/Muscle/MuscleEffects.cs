using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Muscle;

public sealed class MuscleEffects : IDisposable
{
    public MuscleEffects(
        IManagementMusclesClient muscleClient,
        IState<MuscleState> muscleState,
        IAppLogger logger)
    {
        this.muscleClient = muscleClient;
        this.muscleState = muscleState;
        this.logger = logger;
        requestExecutor = new EffectRequestExecutor(
            this.logger,
            nameof(MuscleEffects));
    }
    
    private readonly IManagementMusclesClient muscleClient;
    private readonly IState<MuscleState> muscleState;
    private readonly IAppLogger logger;
    private readonly EffectRequestTracker<CrudOperation> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor;
    private static readonly CrudErrorContexts errorContexts =
        new(ManagementPages.Muscle);
    
    [EffectMethod]
    public Task HandleDeleteMuscleAsync(
        DeleteMuscleAction action,
        IDispatcher dispatcher)
    {
        
        if (!requestTracker.TryStart(
                action.RequestId,
                id => muscleState.Value.DeletionOperations.GetValueOrDefault(action.MuscleId)?.IsActiveRequest(id) == true))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => muscleClient.DeleteMuscleAsync(action.MuscleId, ct),
            onSuccess: () => dispatcher.Dispatch(new DeleteMuscleSuccessAction(action.RequestId, action.MuscleId)),
            onFailure: exception => dispatcher.Dispatch(new DeleteMuscleFailureAction(action.RequestId,
                action.MuscleId, ApiErrorHandler.Handle(exception, errorContexts.Deletion))));
    }

    [EffectMethod]
    public Task HandleLoadMuscleAsync(
        LoadMuscleAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Load,
                action.RequestId,
                muscleState.Value.MuscleLoadingState.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: ct => muscleClient.GetAllMusclesAsync(null, ct),
            onSuccess: muscles =>
                dispatcher.Dispatch(new LoadMuscleSuccessAction(action.RequestId, [..muscles])),
            onFailure: exception =>
                dispatcher.Dispatch(new LoadMuscleFailureAction(action.RequestId, ApiErrorHandler.Handle(exception, errorContexts.List))));
    }

    [EffectMethod]
    public Task HandleLoadMuscleDetailsAsync(
        LoadMuscleDetailsAction action,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.LoadDetails,
                action.RequestId,
                id => muscleState.Value.MuscleDetailsLoadingState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: async ct =>
            {
                var muscle = await muscleClient.GetMuscleAsync(action.MuscleId, null, ct);

                if (muscle.Id != action.MuscleId)
                {
                    throw new InvalidOperationException(
                        "Muscle details response did not match the requested identifier.");
                }

                return muscle;
            },
            onSuccess: muscle =>
                dispatcher.Dispatch(
                    new LoadMuscleDetailsSuccessAction(
                        action.RequestId,
                        muscle)),
            onFailure: exception =>
                dispatcher.Dispatch(
                    new LoadMuscleDetailsFailureAction(
                        action.RequestId,
                        ApiErrorHandler.Handle(
                            exception,
                            errorContexts.Details))));
    }

    [EffectMethod]
    public Task HandleCreateMuscleAsync(
        CreateMuscleAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => muscleClient.CreateMuscleAsync(action.Muscle, ct),
            dispatcher);

    [EffectMethod]
    public Task HandleUpdateMuscleAsync(
        UpdateMuscleAction action,
        IDispatcher dispatcher) =>
        SubmitAsync(
            action.RequestId,
            ct => muscleClient.UpdateMuscleAsync(
                action.MuscleId, action.Muscle, ct),
            dispatcher);

    private Task SubmitAsync(
        Guid requestId,
        Func<CancellationToken, Task<MuscleGetDTO>> submit,
        IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(
                CrudOperation.Submission,
                requestId,
                id => muscleState.Value.MuscleSubmissionState.IsActiveRequest(id)))
        {
            return Task.CompletedTask;
        }

        return requestExecutor.ExecuteAsync(
            requestTracker.Token,
            execute: submit,
            onSuccess: muscle =>
                dispatcher.Dispatch(new MuscleSubmissionSuccessAction(
                    requestId,
                    muscle)),
            onFailure: exception =>
                dispatcher.Dispatch(new MuscleSubmissionFailureAction(
                    requestId,
                    ApiErrorHandler.Handle(
                        exception,
                        errorContexts.Submission))));
    }
    
    public void Dispose() => requestTracker.Dispose();
}



