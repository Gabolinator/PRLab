using Fluxor;
using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public partial class EquipmentPage
{
    [Inject]
    private IState<EquipmentState> EquipmentState { get; set; } = default!;

    [Inject]
    private IDispatcher Dispatcher { get; set; } = default!;

    protected override void OnInitialized()
    {
        base.OnInitialized();

        var loadingState = EquipmentState.Value.EquipmentLoadingState;
        if (!loadingState.IsLoaded && !loadingState.IsLoading)
        {
            LoadEquipment();
        }
    }

    private void LoadEquipment() => Dispatcher.Dispatch(new LoadEquipmentAction());
}
