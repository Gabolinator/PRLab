using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Muscle;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Pages.Muscle;

public partial class MuscleCreate
{
    protected override EntityFormMode Mode => EntityFormMode.Create;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        InitializeForm(new MuscleFormModel());
    }

    protected override void DispatchSubmission(Guid requestId, MuscleFormModel model) =>
        Dispatcher.Dispatch(new CreateMuscleAction(requestId, MuscleMapper.ToCreateDto(model)));
}


