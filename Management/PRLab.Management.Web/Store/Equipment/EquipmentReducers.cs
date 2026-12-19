using System.Collections.Immutable;
using Fluxor;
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
            Equipments = action.Equipments,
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
            EquipmentDetails = action.Equipment,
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
        var listLoadingState = LoadingState.Initial();
        if (state.EquipmentLoadingState.IsLoaded)
        {
            var existing = equipments.FirstOrDefault(equipment => equipment.Id == action.Equipment.Id);
            equipments = existing is null ? equipments.Add(action.Equipment) : equipments.Replace(existing, action.Equipment);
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
}
