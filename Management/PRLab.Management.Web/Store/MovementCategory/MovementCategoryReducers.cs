using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

public static class MovementCategoryReducers
{
    [ReducerMethod]
    public static MovementCategoryState InvalidateAfterImport(MovementCategoryState state, MovementCategoryImportCommittedAction action) =>
        state with { ListLoadingState = LoadingState.Initial(), DetailsLoadingState = LoadingState.Initial(), DetailsId = null, Details = null };

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategory(MovementCategoryState state, LoadMovementCategoryAction action)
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
    public static MovementCategoryState ReduceLoadMovementCategorySuccess(MovementCategoryState state, LoadMovementCategorySuccessAction action)
    {
        if (!state.ListLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Items = [..action.MovementCategories.Where(movementCategory => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, movementCategory.Id)?.IsLoaded != true)
                .Select(movementCategory => state.PreserveVisibility(movementCategory, movementCategory.Id, action.RequestId, operation => operation.ListRequestId, MovementCategoryMapper.WithVisibility))],
            ListLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryFailure(MovementCategoryState state, LoadMovementCategoryFailureAction action)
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
    public static MovementCategoryState ReduceLoadMovementCategoryDetails(MovementCategoryState state, LoadMovementCategoryDetailsAction action)
    {
        if (state.DetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsId = action.MovementCategoryId,
            Details = null,
            DetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryDetailsSuccess(MovementCategoryState state, LoadMovementCategoryDetailsSuccessAction action)
    {
        if (!state.DetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsId != action.MovementCategory.Id)
        {
            return state;
        }

        return state with
        {
            Details = state.PreserveVisibility(action.MovementCategory, action.MovementCategory.Id, action.RequestId, operation => operation.DetailsRequestId, MovementCategoryMapper.WithVisibility),
            DetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryDetailsFailure(MovementCategoryState state, LoadMovementCategoryDetailsFailureAction action) =>
        state.DetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { DetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static MovementCategoryState ReduceCreateMovementCategory(MovementCategoryState state, CreateMovementCategoryAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MovementCategoryState ReduceUpdateMovementCategory(MovementCategoryState state, UpdateMovementCategoryAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MovementCategoryState ReduceMovementCategorySubmissionSuccess(MovementCategoryState state, MovementCategorySubmissionSuccessAction action)
    {
        if (!state.SubmissionLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var movementCategories = state.Items;
        var updatedMovementCategory = state.PreserveVisibility(action.MovementCategory, action.MovementCategory.Id, action.RequestId, operation => operation.SubmissionRequestId, MovementCategoryMapper.WithVisibility);
        var listLoadingState = LoadingState.Initial();
        if (state.ListLoadingState.IsLoaded)
        {
            var existing = movementCategories.FirstOrDefault(movementCategory => movementCategory.Id == action.MovementCategory.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementCategory.Id)?.IsLoaded != true)
                movementCategories = existing is null ? movementCategories.Add(updatedMovementCategory) : movementCategories.Replace(existing, updatedMovementCategory);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Items = movementCategories,
            Details = state.Details?.Id == updatedMovementCategory.Id
                ? updatedMovementCategory
                : state.Details,
            ListLoadingState = listLoadingState,
            SubmissionLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceDeleteMovementCategory(MovementCategoryState state, DeleteMovementCategoryAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementCategoryId) ?? LoadingState.Initial();
        return operation.IsLoaded || !operation.CanStart(action.RequestId) || CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.MovementCategoryId)?.LoadingState.IsLoading == true
            ? state
            : state with { DeletionOperations = state.DeletionOperations.SetItem(action.MovementCategoryId, LoadingState.Loading(action.RequestId)) };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceDeleteMovementCategorySuccess(MovementCategoryState state, DeleteMovementCategorySuccessAction action)
    {
        if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementCategoryId)?.IsActiveRequest(action.RequestId) != true)
            return state;

        var matchesDetails = state.DetailsId == action.MovementCategoryId;
        return state with
        {
            Items = state.Items.RemoveAll(movementCategory => movementCategory.Id == action.MovementCategoryId),
            Details = matchesDetails ? null : state.Details,
            DetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Movement category was not found.") : state.DetailsLoadingState,
            DeletionOperations = state.DeletionOperations.SetItem(action.MovementCategoryId, LoadingState.Success(action.RequestId))
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceDeleteMovementCategoryFailure(MovementCategoryState state, DeleteMovementCategoryFailureAction action) =>
        CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementCategoryId)?.IsActiveRequest(action.RequestId) == true
            ? state with { DeletionOperations = state.DeletionOperations.SetItem(action.MovementCategoryId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    [ReducerMethod]
    public static MovementCategoryState ReduceMovementCategorySubmissionFailure(MovementCategoryState state, MovementCategorySubmissionFailureAction action) =>
        state.SubmissionLoadingState.IsActiveRequest(action.RequestId)
            ? state with
            {
                SubmissionLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static MovementCategoryState StartSubmission(MovementCategoryState state, Guid requestId)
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
    public static MovementCategoryState ReduceChangeVisibility(MovementCategoryState state, ChangeMovementCategoryVisibilityAction action)
    {
        var operation = state.StartVisibilityOperation(action.MovementCategoryId, action.RequestId);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementCategoryId, operation) };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceChangeVisibilitySuccess(MovementCategoryState state, ChangeMovementCategoryVisibilitySuccessAction action)
    {
        var operation = state.ConfirmVisibilityOperation(action.MovementCategoryId, action.RequestId, action.Visibility);
        if (operation is null)
        {
            return state;
        }

        var (items, details) = state.CopyConfirmedVisibility(action.MovementCategoryId, action.Visibility,
            movementCategory => movementCategory.Id, MovementCategoryMapper.WithVisibility);
        return state with
        {
            Items = items,
            Details = details,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementCategoryId, operation)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceChangeVisibilityFailure(MovementCategoryState state, ChangeMovementCategoryVisibilityFailureAction action)
    {
        var operation = state.FailVisibilityOperation(action.MovementCategoryId, action.RequestId, action.Error.Message);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementCategoryId, operation) };
    }
}
