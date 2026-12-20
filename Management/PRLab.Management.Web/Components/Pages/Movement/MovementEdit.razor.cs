using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Movement;
using PRLab.Management.Web.Store.Movement;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Pages.Movement;

public partial class MovementEdit
{
    private Guid? requestedMovementId;
    private Guid detailsRequestId;

    [Parameter]
    public Guid Id { get; set; }

    protected override EntityFormMode Mode => EntityFormMode.Edit;

    private LoadingState? PositionLoadingState => MovementState.Value.PositionOperations.GetValueOrDefault(Id);
    private LoadingState EffectiveSubmissionState => PositionLoadingState is { IsLoading: true } positionState
        ? positionState : SubmissionLoadingState;

    private MovementGetDTO? PositionDetails => MovementState.Value.DetailsLoadingState.IsLoaded &&
        MovementState.Value.DetailsLoadingState.RequestId == detailsRequestId && MovementState.Value.Details?.Id == Id
        ? MovementState.Value.Details : null;

    private string? DetailsError => MovementState.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
        ? ManagementPages.Movement.Messages.NotFound
        : MovementState.Value.DetailsLoadingState.RequestId == detailsRequestId
        ? MovementState.Value.DetailsLoadingState.ErrorMessage
        : null;

    protected override void OnParametersSet()
    {
        if (requestedMovementId != Id)
        {
            LoadDetails();
        }
    }

    protected override void HandleDetailsState(MovementState state)
    {
        if (state.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true)
        {
            ClearForm();
            return;
        }

        if (state.DetailsLoadingState.RequestId == detailsRequestId &&
            state.DetailsLoadingState.IsLoaded && state.Details is { } movement && movement.Id == Id)
        {
            if (FormModel is null)
            {
                InitializeForm(MovementMapper.FromMovement(movement));
            }
            else
            {
                UpdateReadOnlyVisibility(movement.Visibility);
            }
        }
    }

    protected override void DispatchSubmission(Guid requestId, MovementFormModel model) =>
        Dispatcher.Dispatch(new UpdateMovementAction(requestId, Id, MovementMapper.ToUpdateDto(model)));

    private Task SubmitMovementAsync(EditContext context) =>
        PositionLoadingState?.IsLoading == true ? Task.CompletedTask : SubmitAsync(context);

    private void LoadDetails()
    {
        ClearForm();
        requestedMovementId = Id;
        RefreshPositionDetails();
    }

    private void RefreshPositionDetails()
    {
        var action = new LoadMovementDetailsAction(Id);
        detailsRequestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}

