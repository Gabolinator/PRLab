using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.MovementCategory;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Components.Pages.MovementCategory;

public partial class MovementCategoryCreate
{
    protected override EntityFormMode Mode => EntityFormMode.Create;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        InitializeForm(new MovementCategoryFormModel());
    }

    protected override void DispatchSubmission(Guid requestId, MovementCategoryFormModel model) =>
        Dispatcher.Dispatch(new CreateMovementCategoryAction(requestId, MovementCategoryMapper.ToCreateDto(model)));
}

