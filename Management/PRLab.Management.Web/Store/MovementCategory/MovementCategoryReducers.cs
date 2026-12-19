using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

public static class MovementCategoryReducers
{
    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategory(MovementCategoryState state, LoadMovementCategoryAction action)
    {
        var loadingState = state.MovementCategoryLoadingState;
        if (!loadingState.CanStart(action.RequestId))
        {
            return state;
        }

        return state with
        {
            MovementCategoryLoadingState = LoadingState.Loading(action.RequestId, loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategorySuccess(MovementCategoryState state, LoadMovementCategorySuccessAction action)
    {
        if (!state.MovementCategoryLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            MovementCategories = [..action.MovementCategories.Where(movementCategory => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, movementCategory.Id)?.IsLoaded != true)
                .Select(movementCategory => PreserveVisibility(state, movementCategory, action.RequestId, operation => operation.ListRequestId))],
            MovementCategoryLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryFailure(MovementCategoryState state, LoadMovementCategoryFailureAction action)
    {
        var loadingState = state.MovementCategoryLoadingState;
        if (!loadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            MovementCategoryLoadingState = LoadingState.Failure(
                action.RequestId,
                action.Error.Message,
                loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryDetails(MovementCategoryState state, LoadMovementCategoryDetailsAction action)
    {
        if (state.MovementCategoryDetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsMovementCategoryId = action.MovementCategoryId,
            MovementCategoryDetails = null,
            MovementCategoryDetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryDetailsSuccess(MovementCategoryState state, LoadMovementCategoryDetailsSuccessAction action)
    {
        if (!state.MovementCategoryDetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsMovementCategoryId != action.MovementCategory.Id)
        {
            return state;
        }

        return state with
        {
            MovementCategoryDetails = PreserveVisibility(state, action.MovementCategory, action.RequestId, operation => operation.DetailsRequestId),
            MovementCategoryDetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceLoadMovementCategoryDetailsFailure(MovementCategoryState state, LoadMovementCategoryDetailsFailureAction action) =>
        state.MovementCategoryDetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { MovementCategoryDetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static MovementCategoryState ReduceCreateMovementCategory(MovementCategoryState state, CreateMovementCategoryAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MovementCategoryState ReduceUpdateMovementCategory(MovementCategoryState state, UpdateMovementCategoryAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MovementCategoryState ReduceMovementCategorySubmissionSuccess(MovementCategoryState state, MovementCategorySubmissionSuccessAction action)
    {
        if (!state.MovementCategorySubmissionState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var movementCategories = state.MovementCategories;
        var updatedMovementCategory = PreserveVisibility(state, action.MovementCategory, action.RequestId, operation => operation.SubmissionRequestId);
        var listLoadingState = LoadingState.Initial();
        if (state.MovementCategoryLoadingState.IsLoaded)
        {
            var existing = movementCategories.FirstOrDefault(movementCategory => movementCategory.Id == action.MovementCategory.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementCategory.Id)?.IsLoaded != true)
                movementCategories = existing is null ? movementCategories.Add(updatedMovementCategory) : movementCategories.Replace(existing, updatedMovementCategory);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            MovementCategories = movementCategories,
            MovementCategoryDetails = state.MovementCategoryDetails?.Id == updatedMovementCategory.Id
                ? updatedMovementCategory
                : state.MovementCategoryDetails,
            MovementCategoryLoadingState = listLoadingState,
            MovementCategorySubmissionState = LoadingState.Success(action.RequestId)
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

        var matchesDetails = state.DetailsMovementCategoryId == action.MovementCategoryId;
        return state with
        {
            MovementCategories = state.MovementCategories.RemoveAll(movementCategory => movementCategory.Id == action.MovementCategoryId),
            MovementCategoryDetails = matchesDetails ? null : state.MovementCategoryDetails,
            MovementCategoryDetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Movement category was not found.") : state.MovementCategoryDetailsLoadingState,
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
        state.MovementCategorySubmissionState.IsActiveRequest(action.RequestId)
            ? state with
            {
                MovementCategorySubmissionState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static MovementCategoryState StartSubmission(MovementCategoryState state, Guid requestId)
    {
        if (state.MovementCategorySubmissionState.RequestId == requestId)
        {
            return state;
        }

        return state with
        {
            MovementCategorySubmissionState = LoadingState.Loading(requestId),
            SubmissionValidationErrors = ImmutableDictionary<string, ImmutableArray<string>>.Empty
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceChangeVisibility(MovementCategoryState state, ChangeMovementCategoryVisibilityAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.MovementCategoryId) ?? new(LoadingState.Initial());
        if (!operation.LoadingState.CanStart(action.RequestId) ||
            CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MovementCategoryId) is { IsLoading: true } or { IsLoaded: true })
        {
            return state;
        }

        return state with
        {
            VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementCategoryId,
                operation with { LoadingState = LoadingState.Loading(action.RequestId, operation.LoadingState.IsLoaded) })
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceChangeVisibilitySuccess(MovementCategoryState state, ChangeMovementCategoryVisibilitySuccessAction action)
    {
        if (CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.MovementCategoryId)?.LoadingState.IsActiveRequest(action.RequestId) != true)
        {
            return state;
        }

        var existing = state.MovementCategories.FirstOrDefault(movementCategory => movementCategory.Id == action.MovementCategoryId);
        return state with
        {
            MovementCategories = existing is null ? state.MovementCategories : state.MovementCategories.Replace(existing, MovementCategoryMapper.WithVisibility(existing, action.Visibility)),
            MovementCategoryDetails = state.MovementCategoryDetails?.Id == action.MovementCategoryId
                ? MovementCategoryMapper.WithVisibility(state.MovementCategoryDetails, action.Visibility)
                : state.MovementCategoryDetails,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementCategoryId,
                new MovementCategoryVisibilityOperation(LoadingState.Success(action.RequestId), action.Visibility,
                    state.MovementCategoryLoadingState.IsLoading ? state.MovementCategoryLoadingState.RequestId : null,
                    state.MovementCategoryDetailsLoadingState.IsLoading ? state.MovementCategoryDetailsLoadingState.RequestId : null,
                    state.MovementCategorySubmissionState.IsLoading ? state.MovementCategorySubmissionState.RequestId : null))
        };
    }

    [ReducerMethod]
    public static MovementCategoryState ReduceChangeVisibilityFailure(MovementCategoryState state, ChangeMovementCategoryVisibilityFailureAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.MovementCategoryId);
        if (operation?.LoadingState.IsActiveRequest(action.RequestId) != true)
        {
            return state;
        }

        return state with
        {
            VisibilityOperations = state.VisibilityOperations.SetItem(action.MovementCategoryId,
                operation with { LoadingState = LoadingState.Failure(action.RequestId, action.Error.Message, operation.LoadingState.IsLoaded) })
        };
    }

    private static MovementCategoryGetDTO PreserveVisibility(MovementCategoryState state, MovementCategoryGetDTO movementCategory, Guid requestId, Func<MovementCategoryVisibilityOperation, Guid?> getRequestId)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, movementCategory.Id);
        return operation?.ConfirmedVisibility is { } visibility && getRequestId(operation) == requestId
            ? MovementCategoryMapper.WithVisibility(movementCategory, visibility)
            : movementCategory;
    }
}

