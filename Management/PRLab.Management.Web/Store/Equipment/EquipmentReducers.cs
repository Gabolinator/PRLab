using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

public static class EquipmentReducers
{
    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipment(EquipmentState state, LoadEquipmentAction action)
    {
        var loadingState = state.EquipmentLoadingState;
        if (!loadingState.CanStart(action.RequestId))
        {
            return state;
        }

        return state with
        {
            EquipmentLoadingState = LoadingState.Loading(action.RequestId, loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentSuccess(EquipmentState state, LoadEquipmentSuccessAction action)
    {
        if (!state.EquipmentLoadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            Equipments = [..action.Equipments.Where(equipment => state.DeletionOperations.GetValueOrDefault(equipment.Id)?.IsLoaded != true)
                .Select(equipment => PreserveVisibility(state, equipment, action.RequestId, operation => operation.ListRequestId))],
            EquipmentLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentFailure(EquipmentState state, LoadEquipmentFailureAction action)
    {
        var loadingState = state.EquipmentLoadingState;
        if (!loadingState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        return state with
        {
            EquipmentLoadingState = LoadingState.Failure(
                action.RequestId,
                action.Error.Message,
                loadingState.IsLoaded)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentDetails(EquipmentState state, LoadEquipmentDetailsAction action)
    {
        if (state.EquipmentDetailsLoadingState.RequestId == action.RequestId)
        {
            return state;
        }

        return state with
        {
            DetailsEquipmentId = action.EquipmentId,
            EquipmentDetails = null,
            EquipmentDetailsLoadingState = LoadingState.Loading(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentDetailsSuccess(EquipmentState state, LoadEquipmentDetailsSuccessAction action)
    {
        if (!state.EquipmentDetailsLoadingState.IsActiveRequest(action.RequestId) || state.DetailsEquipmentId != action.Equipment.Id)
        {
            return state;
        }

        return state with
        {
            EquipmentDetails = PreserveVisibility(state, action.Equipment, action.RequestId, operation => operation.DetailsRequestId),
            EquipmentDetailsLoadingState = LoadingState.Success(action.RequestId)
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceLoadEquipmentDetailsFailure(EquipmentState state, LoadEquipmentDetailsFailureAction action) =>
        state.EquipmentDetailsLoadingState.IsActiveRequest(action.RequestId)
            ? state with { EquipmentDetailsLoadingState = LoadingState.Failure(action.RequestId, action.Error.Message) }
            : state;

    [ReducerMethod]
    public static EquipmentState ReduceCreateEquipment(EquipmentState state, CreateEquipmentAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static EquipmentState ReduceUpdateEquipment(EquipmentState state, UpdateEquipmentAction action) => StartSubmission(state, action.RequestId);

    [ReducerMethod]
    public static EquipmentState ReduceEquipmentSubmissionSuccess(EquipmentState state, EquipmentSubmissionSuccessAction action)
    {
        if (!state.EquipmentSubmissionState.IsActiveRequest(action.RequestId))
        {
            return state;
        }

        // Invalidate any list request started before the mutation. A cached list can be updated immediately.
        var equipments = state.Equipments;
        var updatedEquipment = PreserveVisibility(state, action.Equipment, action.RequestId, operation => operation.SubmissionRequestId);
        var listLoadingState = LoadingState.Initial();
        if (state.EquipmentLoadingState.IsLoaded)
        {
            var existing = equipments.FirstOrDefault(equipment => equipment.Id == action.Equipment.Id);
            if (state.DeletionOperations.GetValueOrDefault(action.Equipment.Id)?.IsLoaded != true)
                equipments = existing is null ? equipments.Add(updatedEquipment) : equipments.Replace(existing, updatedEquipment);
            listLoadingState = LoadingState.Success(action.RequestId);
        }

        return state with
        {
            Equipments = equipments,
            EquipmentLoadingState = listLoadingState,
            EquipmentSubmissionState = LoadingState.Success(action.RequestId)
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

        var matchesDetails = state.DetailsEquipmentId == action.EquipmentId;
        return state with
        {
            Equipments = state.Equipments.RemoveAll(equipment => equipment.Id == action.EquipmentId),
            EquipmentDetails = matchesDetails ? null : state.EquipmentDetails,
            EquipmentDetailsLoadingState = matchesDetails ? LoadingState.Failure(action.RequestId, "Equipment was not found.") : state.EquipmentDetailsLoadingState,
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
        state.EquipmentSubmissionState.IsActiveRequest(action.RequestId)
            ? state with
            {
                EquipmentSubmissionState = LoadingState.Failure(action.RequestId, action.Error.Message),
                SubmissionValidationErrors = action.Error.ValidationErrors
            }
            : state;

    private static EquipmentState StartSubmission(EquipmentState state, Guid requestId)
    {
        if (state.EquipmentSubmissionState.RequestId == requestId)
        {
            return state;
        }

        return state with
        {
            EquipmentSubmissionState = LoadingState.Loading(requestId),
            SubmissionValidationErrors = ImmutableDictionary<string, ImmutableArray<string>>.Empty
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceChangeVisibility(EquipmentState state, ChangeEquipmentVisibilityAction action)
    {
        var operation = state.VisibilityOperations.GetValueOrDefault(action.EquipmentId) ?? new(LoadingState.Initial());
        if (!operation.LoadingState.CanStart(action.RequestId) ||
            state.DeletionOperations.GetValueOrDefault(action.EquipmentId) is { IsLoading: true } or { IsLoaded: true })
        {
            return state;
        }

        return state with
        {
            VisibilityOperations = state.VisibilityOperations.SetItem(action.EquipmentId,
                operation with { LoadingState = LoadingState.Loading(action.RequestId, operation.LoadingState.IsLoaded) })
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceChangeVisibilitySuccess(EquipmentState state, ChangeEquipmentVisibilitySuccessAction action)
    {
        if (state.VisibilityOperations.GetValueOrDefault(action.EquipmentId)?.LoadingState.IsActiveRequest(action.RequestId) != true)
        {
            return state;
        }

        var existing = state.Equipments.FirstOrDefault(equipment => equipment.Id == action.EquipmentId);
        return state with
        {
            Equipments = existing is null ? state.Equipments : state.Equipments.Replace(existing, EquipmentMapper.WithVisibility(existing, action.Visibility)),
            EquipmentDetails = state.EquipmentDetails?.Id == action.EquipmentId
                ? EquipmentMapper.WithVisibility(state.EquipmentDetails, action.Visibility)
                : state.EquipmentDetails,
            VisibilityOperations = state.VisibilityOperations.SetItem(action.EquipmentId,
                new EquipmentVisibilityOperation(LoadingState.Success(action.RequestId), action.Visibility,
                    state.EquipmentLoadingState.IsLoading ? state.EquipmentLoadingState.RequestId : null,
                    state.EquipmentDetailsLoadingState.IsLoading ? state.EquipmentDetailsLoadingState.RequestId : null,
                    state.EquipmentSubmissionState.IsLoading ? state.EquipmentSubmissionState.RequestId : null))
        };
    }

    [ReducerMethod]
    public static EquipmentState ReduceChangeVisibilityFailure(EquipmentState state, ChangeEquipmentVisibilityFailureAction action)
    {
        var operation = state.VisibilityOperations.GetValueOrDefault(action.EquipmentId);
        if (operation?.LoadingState.IsActiveRequest(action.RequestId) != true)
        {
            return state;
        }

        return state with
        {
            VisibilityOperations = state.VisibilityOperations.SetItem(action.EquipmentId,
                operation with { LoadingState = LoadingState.Failure(action.RequestId, action.Error.Message, operation.LoadingState.IsLoaded) })
        };
    }

    private static EquipmentGetDTO PreserveVisibility(EquipmentState state, EquipmentGetDTO equipment, Guid requestId, Func<EquipmentVisibilityOperation, Guid?> getRequestId)
    {
        var operation = state.VisibilityOperations.GetValueOrDefault(equipment.Id);
        return operation?.ConfirmedVisibility is { } visibility && getRequestId(operation) == requestId
            ? EquipmentMapper.WithVisibility(equipment, visibility)
            : equipment;
    }
}
