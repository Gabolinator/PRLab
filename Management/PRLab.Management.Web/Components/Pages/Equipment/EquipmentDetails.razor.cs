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

    [SupplyParameterFromQuery(Name = ManagementRoutes.Movement.OriginQuery)]
    public string? OriginMovement { get; set; }

    [SupplyParameterFromQuery(Name = ManagementRoutes.Workout.OriginQuery)]
    public string? OriginWorkout { get; set; }

    private string BackHref => ManagementRoutes.Workout.GetDetailsBackRoute(OriginWorkout,
        ManagementRoutes.Movement.GetDetailsBackRoute(OriginMovement, ManagementRoutes.Equipment.List));

    private EquipmentGetDTO? Equipment => State.Value.DetailsLoadingState.IsLoaded &&
        State.Value.DetailsLoadingState.RequestId == requestId && State.Value.Details?.Id == Id
        ? State.Value.Details : null;

    private string? DetailsError => State.Value.DetailsLoadingState.RequestId == requestId
        ? State.Value.DetailsLoadingState.ErrorMessage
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
