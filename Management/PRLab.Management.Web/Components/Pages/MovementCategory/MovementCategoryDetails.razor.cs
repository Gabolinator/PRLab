using Fluxor;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Components.Pages.MovementCategory;

public partial class MovementCategoryDetails
{
    private Guid? requestedId;
    private Guid requestId;

    [Parameter]
    public Guid Id { get; set; }

    [SupplyParameterFromQuery(Name = ManagementRoutes.Movement.OriginQuery)]
    public string? OriginMovement { get; set; }

    private string BackHref => ManagementRoutes.Movement.GetDetailsBackRoute(OriginMovement, ManagementRoutes.MovementCategory.List);

    private MovementCategoryGetDTO? Category => State.Value.DetailsLoadingState.IsLoaded &&
        State.Value.DetailsLoadingState.RequestId == requestId && State.Value.Details?.Id == Id
        ? State.Value.Details : null;

    private string? DetailsError => State.Value.DetailsLoadingState.RequestId == requestId
        ? State.Value.DetailsLoadingState.ErrorMessage
        : State.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
            ? ManagementPages.MovementCategory.Messages.NotFound : null;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (requestedId != Id)
        {
            LoadDetails();
        }
    }

    private Task DeleteCurrentAsync(MovementCategoryGetDTO category) =>
        DeleteAsync(category.Id, category.Name, () => Id == category.Id && Category?.Id == category.Id,
            () =>
            {
                if (Id == category.Id)
                {
                    Navigation.NavigateTo(ManagementRoutes.MovementCategory.List);
                }
            });

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadMovementCategoryDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
