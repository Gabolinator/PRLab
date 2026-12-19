using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.MovementCategory;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Components.Pages.MovementCategory;

public partial class MovementCategoryEdit
{
    private Guid? requestedMovementCategoryId;
    private Guid detailsRequestId;

    [Parameter]
    public Guid Id { get; set; }

    protected override EntityFormMode Mode => EntityFormMode.Edit;

    private string? DetailsError => MovementCategoryState.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
        ? ManagementPages.MovementCategory.Messages.NotFound
        : MovementCategoryState.Value.MovementCategoryDetailsLoadingState.RequestId == detailsRequestId
        ? MovementCategoryState.Value.MovementCategoryDetailsLoadingState.ErrorMessage
        : null;

    protected override void OnParametersSet()
    {
        if (requestedMovementCategoryId != Id)
        {
            LoadDetails();
        }
    }

    protected override void HandleDetailsState(MovementCategoryState state)
    {
        if (state.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true)
        {
            ClearForm();
            return;
        }

        if (state.MovementCategoryDetailsLoadingState.RequestId == detailsRequestId &&
            state.MovementCategoryDetailsLoadingState.IsLoaded && state.MovementCategoryDetails is { } category && category.Id == Id)
        {
            if (FormModel is null)
            {
                InitializeForm(MovementCategoryMapper.FromCategory(category));
            }
            else
            {
                UpdateReadOnlyVisibility(category.Visibility);
            }
        }
    }

    protected override void DispatchSubmission(Guid requestId, MovementCategoryFormModel model) =>
        Dispatcher.Dispatch(new UpdateMovementCategoryAction(requestId, Id, MovementCategoryMapper.ToUpdateDto(model)));

    private void LoadDetails()
    {
        ClearForm();
        requestedMovementCategoryId = Id;
        var action = new LoadMovementCategoryDetailsAction(Id);
        detailsRequestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}

