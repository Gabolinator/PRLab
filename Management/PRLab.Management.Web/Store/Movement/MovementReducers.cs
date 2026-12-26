using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Movement;

public static class MovementReducers
{
    [ReducerMethod]
    public static MovementState InvalidateAfterImport(MovementState state, MovementImportCommittedAction action) =>
        state with { ListLoadingState = LoadingState.Initial(), DetailsLoadingState = LoadingState.Initial(), DetailsId = null, Details = null };

    [ReducerMethod]
    public static MovementState ReduceLoadMovement(MovementState state, LoadMovementAction action)
    {
        var loadingState = state.ListLoadingState;
        if (!loadingState.CanStart(action.RequestId))
        {
            return state;
        }

        return state with
        {
            ListLoadingState = LoadingState.Loading(action.RequestId, loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceLoadMovementSuccess(MovementState state, LoadMovementSuccessAction action)
    {
        if (!state.ListLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Items = [..action.Movements.Where(movement => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, movement.Id)?.IsLoaded != true)
                .Select(movement => state.PreserveVisibility(movement, movement.Id, action.RequestId, operation => operation.ListRequestId, MovementMapper.WithVisibility))],
            ListLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceLoadMovementFailure(MovementState state, LoadMovementFailureAction action)
    {
        var loadingState = state.ListLoadingState;
        if (!loadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            ListLoadingState = LoadingState.Failure(
                action.RequestId,
                action.Error.Message,
                loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceLoadMovementDetails(MovementState state, LoadMovementDetailsAction action)
    {
        if (state.DetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsId = action.MovementId,
            Details = null,
            DetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceLoadMovementDetailsSuccess(MovementState state, LoadMovementDetailsSuccessAction action)
    {
        if (!state.DetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsId != action.Movement.Id)
        {
            return state;
        }

        return state with
        {
            Details = state.PreserveVisibility(action.Movement, action.Movement.Id, action.RequestId, operation => operation.DetailsRequestId, MovementMapper.WithVisibility),
            DetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceLoadMovementDetailsFailure(MovementState state, LoadMovementDetailsFailureAction action) =>
        state.DetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { DetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static MovementState ReduceCreateMovement(MovementState state, CreateMovementAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MovementState ReduceUpdateMovement(MovementState state, UpdateMovementAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MovementState ReduceMovementSubmissionSuccess(MovementState state, MovementSubmissionSuccessAction action)
    {
        if (!state.SubmissionLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var movements = state.Items;
        var updatedMovement = state.PreserveVisibility(action.Movement, action.Movement.Id, action.RequestId, operation => operation.SubmissionRequestId, MovementMapper.WithVisibility);
        var listLoadingState = LoadingState.Initial();
        if (state.ListLoadingState.IsLoaded)
        {
            var existing = movements.FirstOrDefault(movement => movement.Id == action.Movement.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.Movement.Id)?.IsLoaded != true)
                movements = existing is null ? movements.Add(updatedMovement) : movements.Replace(existing, updatedMovement);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Items = movements,
            Details = state.Details?.Id == updatedMovement.Id
                ? updatedMovement
                : state.Details,
            ListLoadingState = listLoadingState,
            SubmissionLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceDeleteMovement(MovementState state, DeleteMovementAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementId) ?? LoadingState.Initial();
        return operation.IsLoaded || !operation.CanStart(action.RequestId) || CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.MovementId)?.LoadingState.IsLoading == true ||
            state.PositionOperations.GetValueOrDefault(action.MovementId)?.IsLoading == true
            ? state
            : state with { DeletionOperations = state.DeletionOperations.SetItem(action.MovementId, LoadingState.Loading(action.RequestId)) };
    }

    [ReducerMethod]
    public static MovementState ReduceDeleteMovementSuccess(MovementState state, DeleteMovementSuccessAction action)
    {
        if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementId)?.IsActiveRequest(action.RequestId) != true)
            return state;

        var matchesDetails = state.DetailsId == action.MovementId;
        return state with
        {
            Items = state.Items.RemoveAll(movement => movement.Id == action.MovementId),
            Details = matchesDetails ? null : state.Details,
            DetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Movement category was not found.") : state.DetailsLoadingState,
            DeletionOperations = state.DeletionOperations.SetItem(action.MovementId, LoadingState.Success(action.RequestId))
        };
    }

    [ReducerMethod]
    public static MovementState ReduceDeleteMovementFailure(MovementState state, DeleteMovementFailureAction action) =>
        CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementId)?.IsActiveRequest(action.RequestId) == true
            ? state with { DeletionOperations = state.DeletionOperations.SetItem(action.MovementId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    [ReducerMethod]
    public static MovementState ReduceMovementSubmissionFailure(MovementState state, MovementSubmissionFailureAction action) =>
        state.SubmissionLoadingState.IsActiveRequest(action.RequestId)
            ? state with
            {
                SubmissionLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static MovementState StartSubmission(MovementState state, Guid requestId)
    {
        if (state.SubmissionLoadingState.RequestId == requestId)
        {
            return state;
        }

        return state with
        {
            SubmissionLoadingState = LoadingState.Loading(requestId),
            SubmissionValidationErrors = ImmutableDictionary<string, ImmutableArray<string>>.Empty
        };
    }

    [ReducerMethod]
    public static MovementState ReduceChangeVisibility(MovementState state, ChangeMovementVisibilityAction action)
    {
        var operation = state.StartVisibilityOperation(action.MovementId, action.RequestId);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementId, operation) };
    }

    [ReducerMethod]
    public static MovementState ReduceChangeVisibilitySuccess(MovementState state, ChangeMovementVisibilitySuccessAction action)
    {
        var operation = state.ConfirmVisibilityOperation(action.MovementId, action.RequestId, action.Visibility);
        if (operation is null)
        {
            return state;
        }

        var (items, details) = state.CopyConfirmedVisibility(action.MovementId, action.Visibility,
            movement => movement.Id, MovementMapper.WithVisibility);
        return state with
        {
            Items = items,
            Details = details,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementId, operation)
        };
    }

    [ReducerMethod]
    public static MovementState ReduceChangeVisibilityFailure(MovementState state, ChangeMovementVisibilityFailureAction action)
    {
        var operation = state.FailVisibilityOperation(action.MovementId, action.RequestId, action.Error.Message);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementId, operation) };
    }
}
