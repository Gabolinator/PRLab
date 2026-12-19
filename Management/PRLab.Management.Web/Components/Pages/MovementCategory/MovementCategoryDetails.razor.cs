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

    private MovementCategoryGetDTO? Category => State.Value.MovementCategoryDetailsLoadingState.IsLoaded &&
        State.Value.MovementCategoryDetailsLoadingState.RequestId == requestId && State.Value.MovementCategoryDetails?.Id == Id
        ? State.Value.MovementCategoryDetails : null;

    private string? DetailsError => State.Value.MovementCategoryDetailsLoadingState.RequestId == requestId
        ? State.Value.MovementCategoryDetailsLoadingState.ErrorMessage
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
