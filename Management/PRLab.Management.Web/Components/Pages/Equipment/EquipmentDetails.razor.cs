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

    private Task DeleteCurrentAsync(EquipmentGetDTO equipment) =>
        DeleteAsync(equipment.Id, equipment.Name, () => Id == equipment.Id && Equipment?.Id == equipment.Id,
            () =>
            {
                if (Id == equipment.Id)
                {
                    Navigation.NavigateTo(ManagementRoutes.Equipment.List);
                }
            });

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadEquipmentDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
