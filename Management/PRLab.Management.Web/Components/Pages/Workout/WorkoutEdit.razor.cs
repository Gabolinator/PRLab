using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Workout;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutEdit
{
    private Guid? requestedWorkoutId;
    private Guid detailsRequestId;

    [Parameter]
    public Guid Id { get; set; }

    protected override EntityFormMode Mode => EntityFormMode.Edit;

    private string? DetailsError => WorkoutState.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
        ? ManagementPages.Workout.Messages.NotFound
        : WorkoutState.Value.DetailsLoadingState.RequestId == detailsRequestId
        ? WorkoutState.Value.DetailsLoadingState.ErrorMessage
        : null;

    protected override void OnParametersSet()
    {
        if (requestedWorkoutId != Id)
        {
            LoadDetails();
        }
    }

    protected override void HandleDetailsState(WorkoutState state)
    {
        if (state.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true)
        {
            ClearForm();
            return;
        }

        if (state.DetailsLoadingState.RequestId == detailsRequestId &&
            state.DetailsLoadingState.IsLoaded && state.Details is { } workout && workout.Id == Id)
        {
            if (FormModel is null)
            {
                InitializeForm(WorkoutMapper.FromWorkout(workout));
            }
            else
            {
                UpdateReadOnlyVisibility(workout.Visibility);
            }
        }
    }

    protected override void DispatchSubmission(Guid requestId, WorkoutFormModel model) =>
        Dispatcher.Dispatch(new UpdateWorkoutAction(requestId, Id, WorkoutMapper.ToUpdateDto(model)));

    private void LoadDetails()
    {
        ClearForm();
        requestedWorkoutId = Id;
        var action = new LoadWorkoutDetailsAction(Id);
        detailsRequestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
