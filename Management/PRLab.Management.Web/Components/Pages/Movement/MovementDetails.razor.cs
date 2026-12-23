using Fluxor;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Movement;

public partial class MovementDetails
{
    private Guid? requestedId;
    private Guid requestId;

    [Parameter]
    public Guid Id { get; set; }

    [SupplyParameterFromQuery(Name = ManagementRoutes.Movement.OriginQuery)]
    public string? OriginMovement { get; set; }

    [SupplyParameterFromQuery(Name = ManagementRoutes.Exercise.OriginQuery)]
    public string? OriginExercise { get; set; }

    private string BackHref => ManagementRoutes.Exercise.GetDetailsBackRoute(OriginExercise,
        ManagementRoutes.Movement.GetDetailsBackRoute(OriginMovement, ManagementRoutes.Movement.List));

    private MovementGetDTO? Movement => State.Value.DetailsLoadingState.IsLoaded &&
        State.Value.DetailsLoadingState.RequestId == requestId && State.Value.Details?.Id == Id
        ? State.Value.Details : null;

    private string? DetailsError => State.Value.DetailsLoadingState.RequestId == requestId
        ? State.Value.DetailsLoadingState.ErrorMessage
        : State.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
            ? ManagementPages.Movement.Messages.NotFound : null;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (requestedId != Id)
        {
            LoadDetails();
        }
    }

    private Task DeleteCurrentAsync(MovementGetDTO movement) =>
        DeleteAsync(movement.Id, movement.Name, () => Id == movement.Id && Movement?.Id == movement.Id,
            () =>
            {
                if (Id == movement.Id)
                {
                    Navigation.NavigateTo(ManagementRoutes.Movement.List);
                }
            });

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadMovementDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
