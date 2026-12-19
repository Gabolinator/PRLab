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

    [Inject]
    private IState<MovementCategoryState> State { get; set; } = default!;

    [Inject]
    private IDispatcher Dispatcher { get; set; } = default!;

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

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadMovementCategoryDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
