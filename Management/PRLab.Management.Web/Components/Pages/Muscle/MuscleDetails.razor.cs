using Fluxor;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Pages.Muscle;

public partial class MuscleDetails
{
    private Guid? requestedId;
    private Guid requestId;

    [Parameter]
    public Guid Id { get; set; }

    [SupplyParameterFromQuery(Name = ManagementRoutes.Movement.OriginQuery)]
    public string? OriginMovement { get; set; }

    private string BackHref => ManagementRoutes.Movement.GetDetailsBackRoute(OriginMovement, ManagementRoutes.Muscle.List);

    private MuscleGetDTO? Muscle => State.Value.DetailsLoadingState.IsLoaded &&
        State.Value.DetailsLoadingState.RequestId == requestId && State.Value.Details?.Id == Id
        ? State.Value.Details : null;

    private string? DetailsError => State.Value.DetailsLoadingState.RequestId == requestId
        ? State.Value.DetailsLoadingState.ErrorMessage
        : State.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
            ? ManagementPages.Muscle.Messages.NotFound : null;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (requestedId != Id)
        {
            LoadDetails();
        }
    }

    private Task DeleteCurrentAsync(MuscleGetDTO muscle) =>
        DeleteAsync(muscle.Id, muscle.Name, () => Id == muscle.Id && Muscle?.Id == muscle.Id,
            () =>
            {
                if (Id == muscle.Id)
                {
                    Navigation.NavigateTo(ManagementRoutes.Muscle.List);
                }
            });

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadMuscleDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}

