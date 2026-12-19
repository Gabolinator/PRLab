using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Equipment;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public partial class EquipmentEdit
{
    private Guid? requestedEquipmentId;
    private Guid detailsRequestId;

    [Parameter]
    public Guid Id { get; set; }

    protected override EntityFormMode Mode => EntityFormMode.Edit;

    private string? DetailsError => EquipmentState.Value.EquipmentDetailsLoadingState.RequestId == detailsRequestId
        ? EquipmentState.Value.EquipmentDetailsLoadingState.ErrorMessage
        : null;

    protected override void OnParametersSet()
    {
        if (requestedEquipmentId != Id)
        {
            LoadDetails();
        }
    }

    protected override void HandleDetailsState(EquipmentState state)
    {
        if (state.EquipmentDetailsLoadingState.RequestId == detailsRequestId &&
            state.EquipmentDetailsLoadingState.IsLoaded && state.EquipmentDetails is { } equipment && equipment.Id == Id)
        {
            if (FormModel is null)
            {
                InitializeForm(EquipmentFormMapper.FromEquipment(equipment));
            }
            else
            {
                UpdateReadOnlyVisibility(equipment.Visibility);
            }
        }
    }

    protected override void DispatchSubmission(Guid requestId, EquipmentFormModel model) =>
        Dispatcher.Dispatch(new UpdateEquipmentAction(requestId, Id, EquipmentFormMapper.ToUpdateDto(model)));

    private void LoadDetails()
    {
        ClearForm();
        requestedEquipmentId = Id;
        var action = new LoadEquipmentDetailsAction(Id);
        detailsRequestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
