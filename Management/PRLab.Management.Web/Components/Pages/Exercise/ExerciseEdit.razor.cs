using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Store.Exercise;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public partial class ExerciseEdit
{
    private Guid? requestedExerciseId;
    private Guid detailsRequestId;

    [Parameter]
    public Guid Id { get; set; }

    protected override EntityFormMode Mode => EntityFormMode.Edit;

    private string? DetailsError => ExerciseState.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
        ? ManagementPages.Exercise.Messages.NotFound
        : ExerciseState.Value.DetailsLoadingState.RequestId == detailsRequestId
        ? ExerciseState.Value.DetailsLoadingState.ErrorMessage
        : null;

    protected override void OnParametersSet()
    {
        if (requestedExerciseId != Id)
        {
            LoadDetails();
        }
    }

    protected override void HandleDetailsState(ExerciseState state)
    {
        if (state.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true)
        {
            ClearForm();
            return;
        }

        if (state.DetailsLoadingState.RequestId == detailsRequestId &&
            state.DetailsLoadingState.IsLoaded && state.Details is { } exercise && exercise.Id == Id)
        {
            if (FormModel is null)
            {
                InitializeForm(ExerciseMapper.FromExercise(exercise));
            }
            else
            {
                UpdateReadOnlyVisibility(exercise.Visibility);
            }
        }
    }

    protected override void DispatchSubmission(Guid requestId, ExerciseFormModel model) =>
        Dispatcher.Dispatch(new UpdateExerciseAction(requestId, Id, ExerciseMapper.ToUpdateDto(model)));

    private void LoadDetails()
    {
        ClearForm();
        requestedExerciseId = Id;
        var action = new LoadExerciseDetailsAction(Id);
        detailsRequestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}

