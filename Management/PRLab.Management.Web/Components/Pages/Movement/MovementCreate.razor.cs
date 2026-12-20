using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Movement;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Movement;

public partial class MovementCreate
{
    protected override EntityFormMode Mode => EntityFormMode.Create;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        InitializeForm(new MovementFormModel());
    }

    protected override void DispatchSubmission(Guid requestId, MovementFormModel model) =>
        Dispatcher.Dispatch(new CreateMovementAction(requestId, MovementMapper.ToCreateDto(model)));
}

