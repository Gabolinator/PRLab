using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Components.Pages.MovementCategory;

public abstract class MovementCategoryActionPageBase : EntityDeletionPageBase<MovementCategoryState>
{
    protected IState<MovementCategoryState> MovementCategoryState => State;
    protected override EntityPageDefinition PageDefinition => ManagementPages.MovementCategory;
    protected override LoadingState? GetDeletionState(Guid id) => State.Value.DeletionOperations.GetValueOrDefault(id);
    protected override bool IsDeletionAllowed(Guid id) =>
        State.Value.VisibilityOperations.GetValueOrDefault(id)?.LoadingState.IsLoading != true;

    protected void EditEntity(Guid id) => Navigation.NavigateTo(ManagementRoutes.MovementCategory.GetEdit(id));

    protected override (object Action, Guid RequestId) CreateDeletionAction(Guid id)
    {
        var action = new DeleteMovementCategoryAction(id);
        return (action, action.RequestId);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<DeleteMovementCategorySuccessAction>(action => CompleteDelete(action.MovementCategoryId, action.RequestId));
        SubscribeToAction<DeleteMovementCategoryFailureAction>(action => CompleteDelete(action.MovementCategoryId, action.RequestId, action.Error.Message));
    }
}
