using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Pages.Muscle;

public abstract class MuscleActionPageBase : EntityDeletionPageBase<MuscleState>
{
    protected IState<MuscleState> MuscleState => State;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Muscle;
    protected override LoadingState? GetDeletionState(Guid id) => State.Value.DeletionOperations.GetValueOrDefault(id);

    protected void EditEntity(Guid id) => Navigation.NavigateTo(ManagementRoutes.Muscle.GetEdit(id));

    protected override (object Action, Guid RequestId) CreateDeletionAction(Guid id)
    {
        var action = new DeleteMuscleAction(id);
        return (action, action.RequestId);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<DeleteMuscleSuccessAction>(action => CompleteDelete(action.MuscleId, action.RequestId));
        SubscribeToAction<DeleteMuscleFailureAction>(action => CompleteDelete(action.MuscleId, action.RequestId, action.Error.Message));
    }
}
