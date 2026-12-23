using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Exercise;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public abstract class ExerciseActionPageBase : EntityDeletionPageBase<ExerciseState>
{
    protected IState<ExerciseState> ExerciseState => State;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Exercise;
    protected override LoadingState? GetDeletionState(Guid id) => State.Value.DeletionOperations.GetValueOrDefault(id);
    protected override bool IsDeletionAllowed(Guid id) =>
        State.Value.VisibilityOperations.GetValueOrDefault(id)?.LoadingState.IsLoading != true;

    protected void EditEntity(Guid id) => Navigation.NavigateTo(ManagementRoutes.Exercise.GetEdit(id));

    protected override (object Action, Guid RequestId) CreateDeletionAction(Guid id)
    {
        var action = new DeleteExerciseAction(id);
        return (action, action.RequestId);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<DeleteExerciseSuccessAction>(action => CompleteDelete(action.ExerciseId, action.RequestId));
        SubscribeToAction<DeleteExerciseFailureAction>(action => CompleteDelete(action.ExerciseId, action.RequestId, action.Error.Message));
    }
}
