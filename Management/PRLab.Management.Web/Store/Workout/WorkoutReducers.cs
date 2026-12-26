using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Workout;

public static class WorkoutReducers
{
    [ReducerMethod]
    public static WorkoutState InvalidateAfterImport(WorkoutState state, WorkoutImportCommittedAction action) =>
        state with { ListLoadingState = LoadingState.Initial(), DetailsLoadingState = LoadingState.Initial(), DetailsId = null, Details = null };

    [ReducerMethod]
    public static WorkoutState ReduceLoadWorkout(WorkoutState state, LoadWorkoutAction action)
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
    public static WorkoutState ReduceLoadWorkoutSuccess(WorkoutState state, LoadWorkoutSuccessAction action)
    {
        if (!state.ListLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Items = [..action.Workouts.Where(workout => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, workout.Id)?.IsLoaded != true)
                .Select(workout => state.PreserveVisibility(workout, workout.Id, action.RequestId, operation => operation.ListRequestId, WorkoutMapper.WithVisibility))],
            ListLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static WorkoutState ReduceLoadWorkoutFailure(WorkoutState state, LoadWorkoutFailureAction action)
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
    public static WorkoutState ReduceLoadWorkoutDetails(WorkoutState state, LoadWorkoutDetailsAction action)
    {
        if (state.DetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsId = action.WorkoutId,
            Details = null,
            DetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static WorkoutState ReduceLoadWorkoutDetailsSuccess(WorkoutState state, LoadWorkoutDetailsSuccessAction action)
    {
        if (!state.DetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsId != action.Workout.Id)
        {
            return state;
        }

        return state with
        {
            Details = state.PreserveVisibility(action.Workout, action.Workout.Id, action.RequestId, operation => operation.DetailsRequestId, WorkoutMapper.WithVisibility),
            DetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static WorkoutState ReduceLoadWorkoutDetailsFailure(WorkoutState state, LoadWorkoutDetailsFailureAction action) =>
        state.DetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { DetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static WorkoutState ReduceCreateWorkout(WorkoutState state, CreateWorkoutAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static WorkoutState ReduceUpdateWorkout(WorkoutState state, UpdateWorkoutAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static WorkoutState ReduceWorkoutSubmissionSuccess(WorkoutState state, WorkoutSubmissionSuccessAction action)
    {
        if (!state.SubmissionLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var Workouts = state.Items;
        var updatedWorkout = state.PreserveVisibility(action.Workout, action.Workout.Id, action.RequestId, operation => operation.SubmissionRequestId, WorkoutMapper.WithVisibility);
        var listLoadingState = LoadingState.Initial();
        if (state.ListLoadingState.IsLoaded)
        {
            var existing = Workouts.FirstOrDefault(Workout => Workout.Id == action.Workout.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.Workout.Id)?.IsLoaded != true)
                Workouts = existing is null ? Workouts.Add(updatedWorkout) : Workouts.Replace(existing, updatedWorkout);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Items = Workouts,
            Details = state.Details?.Id == updatedWorkout.Id
                ? updatedWorkout
                : state.Details,
            ListLoadingState = listLoadingState,
            SubmissionLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static WorkoutState ReduceDeleteWorkout(WorkoutState state, DeleteWorkoutAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.WorkoutId) ?? LoadingState.Initial();
        return operation.IsLoaded || !operation.CanStart(action.RequestId) || CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.WorkoutId)?.LoadingState.IsLoading == true
            ? state
            : state with { DeletionOperations = state.DeletionOperations.SetItem(action.WorkoutId, LoadingState.Loading(action.RequestId)) };
    }

    [ReducerMethod]
    public static WorkoutState ReduceDeleteWorkoutSuccess(WorkoutState state, DeleteWorkoutSuccessAction action)
    {
        if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.WorkoutId)?.IsActiveRequest(action.RequestId) != true)
            return state;

        var matchesDetails = state.DetailsId == action.WorkoutId;
        return state with
        {
            Items = state.Items.RemoveAll(Workout => Workout.Id == action.WorkoutId),
            Details = matchesDetails ? null : state.Details,
            DetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Workout was not found.") : state.DetailsLoadingState,
            DeletionOperations = state.DeletionOperations.SetItem(action.WorkoutId, LoadingState.Success(action.RequestId))
        };
    }

    [ReducerMethod]
    public static WorkoutState ReduceDeleteWorkoutFailure(WorkoutState state, DeleteWorkoutFailureAction action) =>
        CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.WorkoutId)?.IsActiveRequest(action.RequestId) == true
            ? state with { DeletionOperations = state.DeletionOperations.SetItem(action.WorkoutId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    [ReducerMethod]
    public static WorkoutState ReduceWorkoutSubmissionFailure(WorkoutState state, WorkoutSubmissionFailureAction action) =>
        state.SubmissionLoadingState.IsActiveRequest(action.RequestId)
            ? state with
            {
                SubmissionLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static WorkoutState StartSubmission(WorkoutState state, Guid requestId)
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
    public static WorkoutState ReduceChangeVisibility(WorkoutState state, ChangeWorkoutVisibilityAction action)
    {
        var operation = state.StartVisibilityOperation(action.WorkoutId, action.RequestId);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.WorkoutId, operation) };
    }

    [ReducerMethod]
    public static WorkoutState ReduceChangeVisibilitySuccess(WorkoutState state, ChangeWorkoutVisibilitySuccessAction action)
    {
        var operation = state.ConfirmVisibilityOperation(action.WorkoutId, action.RequestId, action.Visibility);
        if (operation is null)
        {
            return state;
        }

        var (items, details) = state.CopyConfirmedVisibility(action.WorkoutId, action.Visibility,
            Workout => Workout.Id, WorkoutMapper.WithVisibility);
        return state with
        {
            Items = items,
            Details = details,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.WorkoutId, operation)
        };
    }

    [ReducerMethod]
    public static WorkoutState ReduceChangeVisibilityFailure(WorkoutState state, ChangeWorkoutVisibilityFailureAction action)
    {
        var operation = state.FailVisibilityOperation(action.WorkoutId, action.RequestId, action.Error.Message);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.WorkoutId, operation) };
    }
}
