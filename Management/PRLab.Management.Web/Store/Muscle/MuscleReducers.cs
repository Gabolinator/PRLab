using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Muscle;

public static class MuscleReducers
{
    [ReducerMethod]
    public static MuscleState ReduceLoadMuscle(MuscleState state, LoadMuscleAction action)
    {
        var loadingState = state.MuscleLoadingState;
        if (!loadingState.CanStart(action.RequestId))
        {
            return state;
        }

        return state with
        {
            MuscleLoadingState = LoadingState.Loading(action.RequestId, loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleSuccess(MuscleState state, LoadMuscleSuccessAction action)
    {
        if (!state.MuscleLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Muscles = [..action.Muscles.Where(muscle => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, muscle.Id)?.IsLoaded != true)],
            MuscleLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleFailure(MuscleState state, LoadMuscleFailureAction action)
    {
        var loadingState = state.MuscleLoadingState;
        if (!loadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            MuscleLoadingState = LoadingState.Failure(
                action.RequestId,
                action.Error.Message,
                loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleDetails(MuscleState state, LoadMuscleDetailsAction action)
    {
        if (state.MuscleDetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsMuscleId = action.MuscleId,
            MuscleDetails = null,
            MuscleDetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleDetailsSuccess(MuscleState state, LoadMuscleDetailsSuccessAction action)
    {
        if (!state.MuscleDetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsMuscleId != action.Muscle.Id)
        {
            return state;
        }

        return state with
        {
            MuscleDetails = action.Muscle,
            MuscleDetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static MuscleState ReduceLoadMuscleDetailsFailure(MuscleState state, LoadMuscleDetailsFailureAction action) =>
        state.MuscleDetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { MuscleDetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static MuscleState ReduceCreateMuscle(MuscleState state, CreateMuscleAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MuscleState ReduceUpdateMuscle(MuscleState state, UpdateMuscleAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static MuscleState ReduceMuscleSubmissionSuccess(MuscleState state, MuscleSubmissionSuccessAction action)
    {
        if (!state.MuscleSubmissionState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var muscles = state.Muscles;
        var updatedMuscle = action.Muscle;
        var listLoadingState = LoadingState.Initial();
        if (state.MuscleLoadingState.IsLoaded)
        {
            var existing = muscles.FirstOrDefault(muscle => muscle.Id == action.Muscle.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.Muscle.Id)?.IsLoaded != true)
                muscles = existing is null ? muscles.Add(updatedMuscle) : muscles.Replace(existing, updatedMuscle);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Muscles = muscles,
            MuscleDetails = state.MuscleDetails?.Id == updatedMuscle.Id
                ? updatedMuscle
                : state.MuscleDetails,
            MuscleLoadingState = listLoadingState,
            MuscleSubmissionState = LoadingState.Success(action.RequestId)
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

        var matchesDetails = state.DetailsMuscleId == action.MuscleId;
        return state with
        {
            Muscles = state.Muscles.RemoveAll(muscle => muscle.Id == action.MuscleId),
            MuscleDetails = matchesDetails ? null : state.MuscleDetails,
            MuscleDetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Muscle was not found.") : state.MuscleDetailsLoadingState,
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
        state.MuscleSubmissionState.IsActiveRequest(action.RequestId)
            ? state with
            {
                MuscleSubmissionState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static MuscleState StartSubmission(MuscleState state, Guid requestId)
    {
        if (state.MuscleSubmissionState.RequestId == requestId)
        {
            return state;
        }

        return state with
        {
            MuscleSubmissionState = LoadingState.Loading(requestId),
            SubmissionValidationErrors = ImmutableDictionary<string, ImmutableArray<string>>.Empty
        };
    }

}


