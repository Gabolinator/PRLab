using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Exercise;

public static class ExerciseReducers
{
    [ReducerMethod]
    public static ExerciseState InvalidateAfterImport(ExerciseState state, ExerciseImportCommittedAction action) =>
        state with { ListLoadingState = LoadingState.Initial(), DetailsLoadingState = LoadingState.Initial(), DetailsId = null, Details = null };

    [ReducerMethod]
    public static ExerciseState ReduceLoadExercise(ExerciseState state, LoadExerciseAction action)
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
    public static ExerciseState ReduceLoadExerciseSuccess(ExerciseState state, LoadExerciseSuccessAction action)
    {
        if (!state.ListLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Items = [..action.Exercises.Where(exercise => CollectionExtensions.GetValueOrDefault(state.DeletionOperations, exercise.Id)?.IsLoaded != true)
                .Select(exercise => state.PreserveVisibility(exercise, exercise.Id, action.RequestId, operation => operation.ListRequestId, ExerciseMapper.WithVisibility))],
            ListLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static ExerciseState ReduceLoadExerciseFailure(ExerciseState state, LoadExerciseFailureAction action)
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
    public static ExerciseState ReduceLoadExerciseDetails(ExerciseState state, LoadExerciseDetailsAction action)
    {
        if (state.DetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsId = action.ExerciseId,
            Details = null,
            DetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static ExerciseState ReduceLoadExerciseDetailsSuccess(ExerciseState state, LoadExerciseDetailsSuccessAction action)
    {
        if (!state.DetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsId != action.Exercise.Id)
        {
            return state;
        }

        return state with
        {
            Details = state.PreserveVisibility(action.Exercise, action.Exercise.Id, action.RequestId, operation => operation.DetailsRequestId, ExerciseMapper.WithVisibility),
            DetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static ExerciseState ReduceLoadExerciseDetailsFailure(ExerciseState state, LoadExerciseDetailsFailureAction action) =>
        state.DetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { DetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static ExerciseState ReduceCreateExercise(ExerciseState state, CreateExerciseAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static ExerciseState ReduceUpdateExercise(ExerciseState state, UpdateExerciseAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static ExerciseState ReduceExerciseSubmissionSuccess(ExerciseState state, ExerciseSubmissionSuccessAction action)
    {
        if (!state.SubmissionLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var exercises = state.Items;
        var updatedExercise = state.PreserveVisibility(action.Exercise, action.Exercise.Id, action.RequestId, operation => operation.SubmissionRequestId, ExerciseMapper.WithVisibility);
        var listLoadingState = LoadingState.Initial();
        if (state.ListLoadingState.IsLoaded)
        {
            var existing = exercises.FirstOrDefault(exercise => exercise.Id == action.Exercise.Id);
            if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.Exercise.Id)?.IsLoaded != true)
                exercises = existing is null ? exercises.Add(updatedExercise) : exercises.Replace(existing, updatedExercise);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Items = exercises,
            Details = state.Details?.Id == updatedExercise.Id
                ? updatedExercise
                : state.Details,
            ListLoadingState = listLoadingState,
            SubmissionLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static ExerciseState ReduceDeleteExercise(ExerciseState state, DeleteExerciseAction action)
    {
        var operation = CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.ExerciseId) ?? LoadingState.Initial();
        return operation.IsLoaded || !operation.CanStart(action.RequestId) || CollectionExtensions.GetValueOrDefault(state.VisibilityOperations, action.ExerciseId)?.LoadingState.IsLoading == true
            ? state
            : state with { DeletionOperations = state.DeletionOperations.SetItem(action.ExerciseId, LoadingState.Loading(action.RequestId)) };
    }

    [ReducerMethod]
    public static ExerciseState ReduceDeleteExerciseSuccess(ExerciseState state, DeleteExerciseSuccessAction action)
    {
        if (CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.ExerciseId)?.IsActiveRequest(action.RequestId) != true)
            return state;

        var matchesDetails = state.DetailsId == action.ExerciseId;
        return state with
        {
            Items = state.Items.RemoveAll(exercise => exercise.Id == action.ExerciseId),
            Details = matchesDetails ? null : state.Details,
            DetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Exercise was not found.") : state.DetailsLoadingState,
            DeletionOperations = state.DeletionOperations.SetItem(action.ExerciseId, LoadingState.Success(action.RequestId))
        };
    }

    [ReducerMethod]
    public static ExerciseState ReduceDeleteExerciseFailure(ExerciseState state, DeleteExerciseFailureAction action) =>
        CollectionExtensions.GetValueOrDefault(state.DeletionOperations, action.ExerciseId)?.IsActiveRequest(action.RequestId) == true
            ? state with { DeletionOperations = state.DeletionOperations.SetItem(action.ExerciseId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    [ReducerMethod]
    public static ExerciseState ReduceExerciseSubmissionFailure(ExerciseState state, ExerciseSubmissionFailureAction action) =>
        state.SubmissionLoadingState.IsActiveRequest(action.RequestId)
            ? state with
            {
                SubmissionLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static ExerciseState StartSubmission(ExerciseState state, Guid requestId)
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
    public static ExerciseState ReduceChangeVisibility(ExerciseState state, ChangeExerciseVisibilityAction action)
    {
        var operation = state.StartVisibilityOperation(action.ExerciseId, action.RequestId);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.ExerciseId, operation) };
    }

    [ReducerMethod]
    public static ExerciseState ReduceChangeVisibilitySuccess(ExerciseState state, ChangeExerciseVisibilitySuccessAction action)
    {
        var operation = state.ConfirmVisibilityOperation(action.ExerciseId, action.RequestId, action.Visibility);
        if (operation is null)
        {
            return state;
        }

        var (items, details) = state.CopyConfirmedVisibility(action.ExerciseId, action.Visibility,
            exercise => exercise.Id, ExerciseMapper.WithVisibility);
        return state with
        {
            Items = items,
            Details = details,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.ExerciseId, operation)
        };
    }

    [ReducerMethod]
    public static ExerciseState ReduceChangeVisibilityFailure(ExerciseState state, ChangeExerciseVisibilityFailureAction action)
    {
        var operation = state.FailVisibilityOperation(action.ExerciseId, action.RequestId, action.Error.Message);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.ExerciseId, operation) };
    }
}
