using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public abstract class EquipmentActionPageBase : EntityDeletionPageBase<EquipmentState>
{
    protected IState<EquipmentState> EquipmentState => State;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Equipment;
    protected override LoadingState? GetDeletionState(Guid id) => State.Value.DeletionOperations.GetValueOrDefault(id);
    protected override bool IsDeletionAllowed(Guid id) =>
        State.Value.VisibilityOperations.GetValueOrDefault(id)?.LoadingState.IsLoading != true;

    protected void EditEntity(Guid id) => Navigation.NavigateTo(ManagementRoutes.Equipment.GetEdit(id));

    protected override (object Action, Guid RequestId) CreateDeletionAction(Guid id)
    {
        var action = new DeleteEquipmentAction(id);
        return (action, action.RequestId);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<DeleteEquipmentSuccessAction>(action => CompleteDelete(action.EquipmentId, action.RequestId));
        SubscribeToAction<DeleteEquipmentFailureAction>(action => CompleteDelete(action.EquipmentId, action.RequestId, action.Error.Message));
    }
}
