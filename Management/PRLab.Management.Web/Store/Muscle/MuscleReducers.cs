using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Muscle;

public static class MuscleReducers
{
    [ReducerMethod]
    public static MuscleState InvalidateAfterImport(MuscleState state, MuscleImportCommittedAction action) =>
        state with { ListLoadingState = LoadingState.Initial(), DetailsLoadingState = LoadingState.Initial(), DetailsId = null, Details = null };

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscle(MuscleState state, LoadMuscleAction action)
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
    public static MuscleState ReduceLoadMuscleSuccess(MuscleState state, LoadMuscleSuccessAction action)
    {
        if (!state.ListLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Items = [..action.Muscles.Where(muscle => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, muscle.Id)?.IsLoaded != true)],
            ListLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleFailure(MuscleState state, LoadMuscleFailureAction action)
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
    public static MuscleState ReduceLoadMuscleDetails(MuscleState state, LoadMuscleDetailsAction action)
    {
        if (state.DetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsId = action.MuscleId,
            Details = null,
            DetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleDetailsSuccess(MuscleState state, LoadMuscleDetailsSuccessAction action)
    {
        if (!state.DetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsId != action.Muscle.Id)
        {
            return state;
        }

        return state with
        {
            Details = action.Muscle,
            DetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleDetailsFailure(MuscleState state, LoadMuscleDetailsFailureAction action) =>
        state.DetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { DetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static MuscleState ReduceCreateMuscle(MuscleState state, CreateMuscleAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MuscleState ReduceUpdateMuscle(MuscleState state, UpdateMuscleAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MuscleState ReduceMuscleSubmissionSuccess(MuscleState state, MuscleSubmissionSuccessAction action)
    {
        if (!state.SubmissionLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var muscles = state.Items;
        var updatedMuscle = action.Muscle;
        var listLoadingState = LoadingState.Initial();
        if (state.ListLoadingState.IsLoaded)
        {
            var existing = muscles.FirstOrDefault(muscle => muscle.Id == action.Muscle.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.Muscle.Id)?.IsLoaded != true)
                muscles = existing is null ? muscles.Add(updatedMuscle) : muscles.Replace(existing, updatedMuscle);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Items = muscles,
            Details = state.Details?.Id == updatedMuscle.Id
                ? updatedMuscle
                : state.Details,
            ListLoadingState = listLoadingState,
            SubmissionLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceDeleteMuscle(MuscleState state, DeleteMuscleAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MuscleId) ?? LoadingState.Initial();
        return operation.IsLoaded || !operation.CanStart(action.RequestId)
            ? state
            : state with { DeletionOperations = state.DeletionOperations.SetItem(action.MuscleId, LoadingState.Loading(action.RequestId)) };
    }

    [ReducerMethod]
    public static MuscleState ReduceDeleteMuscleSuccess(MuscleState state, DeleteMuscleSuccessAction action)
    {
        if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MuscleId)?.IsActiveRequest(action.RequestId) != true)
            return state;

        var matchesDetails = state.DetailsId == action.MuscleId;
        return state with
        {
            Items = state.Items.RemoveAll(muscle => muscle.Id == action.MuscleId),
            Details = matchesDetails ? null : state.Details,
            DetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Muscle was not found.") : state.DetailsLoadingState,
            DeletionOperations = state.DeletionOperations.SetItem(action.MuscleId, LoadingState.Success(action.RequestId))
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceDeleteMuscleFailure(MuscleState state, DeleteMuscleFailureAction action) =>
        CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.MuscleId)?.IsActiveRequest(action.RequestId) == true
            ? state with { DeletionOperations = state.DeletionOperations.SetItem(action.MuscleId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    [ReducerMethod]
    public static MuscleState ReduceMuscleSubmissionFailure(MuscleState state, MuscleSubmissionFailureAction action) =>
        state.SubmissionLoadingState.IsActiveRequest(action.RequestId)
            ? state with
            {
                SubmissionLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static MuscleState StartSubmission(MuscleState state, Guid requestId)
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

}


