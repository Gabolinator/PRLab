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
                action.ErrorMessage,
                loadingState.IsLoaded)
        };
    }
}
