using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

public static class EquipmentReducers
{
    [ReducerMethod]
    public static EquipmentState InvalidateAfterImport(EquipmentState state, EquipmentImportCommittedAction action) =>
        state with { ListLoadingState = LoadingState.Initial(), DetailsLoadingState = LoadingState.Initial(), DetailsId = null, Details = null };

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipment(EquipmentState state, LoadEquipmentAction action)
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
    public static EquipmentState ReduceLoadEquipmentSuccess(EquipmentState state, LoadEquipmentSuccessAction action)
    {
        if (!state.ListLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Items = [..action.Equipments.Where(equipment => state.DeletionOperations.GetValueOrDefault(equipment.Id)?.IsLoaded != true)
                .Select(equipment => state.PreserveVisibility(equipment, equipment.Id, action.RequestId, operation => operation.ListRequestId, EquipmentMapper.WithVisibility))],
            ListLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentFailure(EquipmentState state, LoadEquipmentFailureAction action)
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
    public static EquipmentState ReduceLoadEquipmentDetails(EquipmentState state, LoadEquipmentDetailsAction action)
    {
        if (state.DetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsId = action.EquipmentId,
            Details = null,
            DetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentDetailsSuccess(EquipmentState state, LoadEquipmentDetailsSuccessAction action)
    {
        if (!state.DetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsId != action.Equipment.Id)
        {
            return state;
        }

        return state with
        {
            Details = state.PreserveVisibility(action.Equipment, action.Equipment.Id, action.RequestId, operation => operation.DetailsRequestId, EquipmentMapper.WithVisibility),
            DetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentDetailsFailure(EquipmentState state, LoadEquipmentDetailsFailureAction action) =>
        state.DetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { DetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static EquipmentState ReduceCreateEquipment(EquipmentState state, CreateEquipmentAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static EquipmentState ReduceUpdateEquipment(EquipmentState state, UpdateEquipmentAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static EquipmentState ReduceEquipmentSubmissionSuccess(EquipmentState state, EquipmentSubmissionSuccessAction action)
    {
        if (!state.SubmissionLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var equipments = state.Items;
        var updatedEquipment = state.PreserveVisibility(action.Equipment, action.Equipment.Id, action.RequestId, operation => operation.SubmissionRequestId, EquipmentMapper.WithVisibility);
        var listLoadingState = LoadingState.Initial();
        if (state.ListLoadingState.IsLoaded)
        {
            var existing = equipments.FirstOrDefault(equipment => equipment.Id == action.Equipment.Id);
            if (state.DeletionOperations.GetValueOrDefault(action.Equipment.Id)?.IsLoaded != true)
                equipments = existing is null ? equipments.Add(updatedEquipment) : equipments.Replace(existing, updatedEquipment);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Items = equipments,
            ListLoadingState = listLoadingState,
            SubmissionLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceDeleteEquipment(EquipmentState state, DeleteEquipmentAction action)
    {
        var operation = state.DeletionOperations.GetValueOrDefault(action.EquipmentId) ?? LoadingState.Initial();
        return operation.IsLoaded || !operation.CanStart(action.RequestId) || state.VisibilityOperations.GetValueOrDefault(action.EquipmentId)?.LoadingState.IsLoading == true
            ? state
            : state with { DeletionOperations = state.DeletionOperations.SetItem(action.EquipmentId, LoadingState.Loading(action.RequestId)) };
    }

    [ReducerMethod]
    public static EquipmentState ReduceDeleteEquipmentSuccess(EquipmentState state, DeleteEquipmentSuccessAction action)
    {
        if (state.DeletionOperations.GetValueOrDefault(action.EquipmentId)?.IsActiveRequest(action.RequestId) != true)
            return state;

        var matchesDetails = state.DetailsId == action.EquipmentId;
        return state with
        {
            Items = state.Items.RemoveAll(equipment => equipment.Id == action.EquipmentId),
            Details = matchesDetails ? null : state.Details,
            DetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Equipment was not found.") : state.DetailsLoadingState,
            DeletionOperations = state.DeletionOperations.SetItem(action.EquipmentId, LoadingState.Success(action.RequestId))
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceDeleteEquipmentFailure(EquipmentState state, DeleteEquipmentFailureAction action) =>
        state.DeletionOperations.GetValueOrDefault(action.EquipmentId)?.IsActiveRequest(action.RequestId) == true
            ? state with { DeletionOperations = state.DeletionOperations.SetItem(action.EquipmentId, LoadingState.Failure(action.RequestId, action.Error.Message)) }
            : state;

    [ReducerMethod]
    public static EquipmentState ReduceEquipmentSubmissionFailure(EquipmentState state, EquipmentSubmissionFailureAction action) =>
        state.SubmissionLoadingState.IsActiveRequest(action.RequestId)
            ? state with
            {
                SubmissionLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static EquipmentState StartSubmission(EquipmentState state, Guid requestId)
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
    public static EquipmentState ReduceChangeVisibility(EquipmentState state, ChangeEquipmentVisibilityAction action)
    {
        var operation = state.StartVisibilityOperation(action.EquipmentId, action.RequestId);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.EquipmentId, operation) };
    }

    [ReducerMethod]
    public static EquipmentState ReduceChangeVisibilitySuccess(EquipmentState state, ChangeEquipmentVisibilitySuccessAction action)
    {
        var operation = state.ConfirmVisibilityOperation(action.EquipmentId, action.RequestId, action.Visibility);
        if (operation is null)
        {
            return state;
        }

        var (items, details) = state.CopyConfirmedVisibility(action.EquipmentId, action.Visibility,
            equipment => equipment.Id, EquipmentMapper.WithVisibility);
        return state with
        {
            Items = items,
            Details = details,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.EquipmentId, operation)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceChangeVisibilityFailure(EquipmentState state, ChangeEquipmentVisibilityFailureAction action)
    {
        var operation = state.FailVisibilityOperation(action.EquipmentId, action.RequestId, action.Error.Message);
        return operation is null
            ? state
            : state with { VisibilityOperations = state.VisibilityOperations.SetItem(action.EquipmentId, operation) };
    }
}
