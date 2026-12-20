using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Movement;

public abstract class MovementActionPageBase : EntityDeletionPageBase<MovementState>
{
    protected IState<MovementState> MovementState => State;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Movement;
    protected override LoadingState? GetDeletionState(Guid id) => State.Value.DeletionOperations.GetValueOrDefault(id);
    protected override bool IsDeletionAllowed(Guid id) =>
        State.Value.VisibilityOperations.GetValueOrDefault(id)?.LoadingState.IsLoading != true &&
        State.Value.PositionOperations.GetValueOrDefault(id)?.IsLoading != true;

    protected void EditEntity(Guid id) => Navigation.NavigateTo(ManagementRoutes.Movement.GetEdit(id));

    protected override (object Action, Guid RequestId) CreateDeletionAction(Guid id)
    {
        var action = new DeleteMovementAction(id);
        return (action, action.RequestId);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<DeleteMovementSuccessAction>(action => CompleteDelete(action.MovementId, action.RequestId));
        SubscribeToAction<DeleteMovementFailureAction>(action => CompleteDelete(action.MovementId, action.RequestId, action.Error.Message));
    }
}
