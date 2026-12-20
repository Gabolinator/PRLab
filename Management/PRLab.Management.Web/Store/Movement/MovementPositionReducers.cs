using Fluxor;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Movement;

public static class MovementPositionReducers
{
    [ReducerMethod]
    public static MovementState ReduceSavePosition(MovementState state, SaveMovementPositionAction action) =>
        Start(state, action.MovementId, action.RequestId);

    [ReducerMethod]
    public static MovementState ReduceDeletePosition(MovementState state, DeleteMovementPositionAction action) =>
        Start(state, action.MovementId, action.RequestId);

    [ReducerMethod]
    public static MovementState ReduceChangeDefault(MovementState state, ChangeMovementDefaultPositionAction action) =>
        Start(state, action.MovementId, action.RequestId);

    [ReducerMethod]
    public static MovementState ReduceSuccess(MovementState state, MovementPositionSuccessAction action) =>
        state.PositionOperations.GetValueOrDefault(action.MovementId)?.IsActiveRequest(action.RequestId) == true
            ? state with
            {
                PositionOperations = state.PositionOperations.SetItem(action.MovementId, LoadingState.Success(action.RequestId)),
                ListLoadingState = LoadingState.Initial()
            }
            : state;

    [ReducerMethod]
    public static MovementState ReduceFailure(MovementState state, MovementPositionFailureAction action) =>
        state.PositionOperations.GetValueOrDefault(action.MovementId)?.IsActiveRequest(action.RequestId) == true
            ? state with { PositionOperations = state.PositionOperations.SetItem(action.MovementId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    private static MovementState Start(MovementState state, Guid movementId, Guid requestId)
    {
        var operation = state.PositionOperations.GetValueOrDefault(movementId) ?? LoadingState.Initial();
        return !operation.CanStart(requestId) || state.DeletionOperations.GetValueOrDefault(movementId) is { IsLoading: true } or { IsLoaded: true }
            ? state
            : state with { PositionOperations = state.PositionOperations.SetItem(movementId, LoadingState.Loading(requestId)) };
    }
}
