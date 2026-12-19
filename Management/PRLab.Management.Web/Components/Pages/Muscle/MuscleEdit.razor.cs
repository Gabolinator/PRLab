using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Muscle;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Pages.Muscle;

public partial class MuscleEdit
{
    private Guid? requestedMuscleId;
    private Guid detailsRequestId;

    [Parameter]
    public Guid Id { get; set; }

    protected override EntityFormMode Mode => EntityFormMode.Edit;

    private string? DetailsError => MuscleState.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
        ? ManagementPages.Muscle.Messages.NotFound
        : MuscleState.Value.DetailsLoadingState.RequestId == detailsRequestId
        ? MuscleState.Value.DetailsLoadingState.ErrorMessage
        : null;

    protected override void OnParametersSet()
    {
        if (requestedMuscleId != Id)
        {
            LoadDetails();
        }
    }

    protected override void HandleDetailsState(MuscleState state)
    {
        if (state.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true)
        {
            ClearForm();
            return;
        }

        if (FormModel is null && state.DetailsLoadingState.RequestId == detailsRequestId &&
            state.DetailsLoadingState.IsLoaded && state.Details is { } muscle && muscle.Id == Id)
        {
            InitializeForm(MuscleMapper.FromMuscle(muscle));
        }
    }

    protected override void DispatchSubmission(Guid requestId, MuscleFormModel model) =>
        Dispatcher.Dispatch(new UpdateMuscleAction(requestId, Id, MuscleMapper.ToUpdateDto(model)));

    private void LoadDetails()
    {
        ClearForm();
        requestedMuscleId = Id;
        var action = new LoadMuscleDetailsAction(Id);
        detailsRequestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}


