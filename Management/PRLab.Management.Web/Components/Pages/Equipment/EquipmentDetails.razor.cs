using Fluxor;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public partial class EquipmentDetails
{
    private Guid? requestedId;
    private Guid requestId;

    [Parameter]
    public Guid Id { get; set; }

    [Inject]
    private IState<EquipmentState> State { get; set; } = default!;

    [Inject]
    private IDispatcher Dispatcher { get; set; } = default!;

    private EquipmentGetDTO? Equipment => State.Value.EquipmentDetailsLoadingState.IsLoaded &&
        State.Value.EquipmentDetailsLoadingState.RequestId == requestId && State.Value.EquipmentDetails?.Id == Id
        ? State.Value.EquipmentDetails : null;

    private string? DetailsError => State.Value.EquipmentDetailsLoadingState.RequestId == requestId
        ? State.Value.EquipmentDetailsLoadingState.ErrorMessage
        : State.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
            ? ManagementPages.Equipment.Messages.NotFound : null;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (requestedId != Id)
        {
            LoadDetails();
        }
    }

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadEquipmentDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
