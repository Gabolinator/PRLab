using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Pages.Workout;

public abstract class WorkoutActionPageBase : EntityDeletionPageBase<WorkoutState>
{
    protected IState<WorkoutState> WorkoutState => State;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Workout;
    protected override LoadingState? GetDeletionState(Guid id) => State.Value.DeletionOperations.GetValueOrDefault(id);
    protected override bool IsDeletionAllowed(Guid id) =>
        State.Value.VisibilityOperations.GetValueOrDefault(id)?.LoadingState.IsLoading != true;

    protected void EditEntity(Guid id) => Navigation.NavigateTo(ManagementRoutes.Workout.GetEdit(id));

    protected override (object Action, Guid RequestId) CreateDeletionAction(Guid id)
    {
        var action = new DeleteWorkoutAction(id);
        return (action, action.RequestId);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<DeleteWorkoutSuccessAction>(action => CompleteDelete(action.WorkoutId, action.RequestId));
        SubscribeToAction<DeleteWorkoutFailureAction>(action => CompleteDelete(action.WorkoutId, action.RequestId, action.Error.Message));
    }
}
