using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Movement;

public sealed class MovementPositionEffects(IManagementMovementsClient client, IState<MovementState> state, IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<Guid> requestTracker = new();
    private readonly EffectRequestExecutor requestExecutor = new(logger, nameof(MovementPositionEffects));

    [EffectMethod]
    public Task SaveAsync(SaveMovementPositionAction action, IDispatcher dispatcher) =>
        ExecuteAsync(action.MovementId, action.RequestId, ct => action.PositionId is { } id
            ? client.UpdateExecutionPositionAsync(action.MovementId, id, action.Position, ct)
            : client.CreateExecutionPositionAsync(action.MovementId, action.Position, ct), dispatcher);

    [EffectMethod]
    public Task DeleteAsync(DeleteMovementPositionAction action, IDispatcher dispatcher) =>
        ExecuteAsync(action.MovementId, action.RequestId,
            ct => client.DeleteExecutionPositionAsync(action.MovementId, action.PositionId, ct), dispatcher);

    [EffectMethod]
    public Task ChangeDefaultAsync(ChangeMovementDefaultPositionAction action, IDispatcher dispatcher) =>
        ExecuteAsync(action.MovementId, action.RequestId, ct => action.PositionId is { } id
            ? client.SetDefaultExecutionPositionAsync(action.MovementId, action.Intent, new() { PositionId = id }, ct)
            : client.ClearDefaultExecutionPositionAsync(action.MovementId, action.Intent, ct), dispatcher);

    public void Dispose() => requestTracker.Dispose();

    private Task ExecuteAsync(Guid movementId, Guid requestId, Func<CancellationToken, Task> execute, IDispatcher dispatcher)
    {
        if (!requestTracker.TryStart(movementId, requestId, id => state.Value.PositionOperations.GetValueOrDefault(movementId)?.IsActiveRequest(id) == true))
            return Task.CompletedTask;

        return requestExecutor.ExecuteAsync(requestTracker.Token, execute,
            onSuccess: () => dispatcher.Dispatch(new MovementPositionSuccessAction(movementId, requestId)),
            onFailure: exception => dispatcher.Dispatch(new MovementPositionFailureAction(movementId, requestId, ApiErrorHandler.Handle(exception))));
    }
}
