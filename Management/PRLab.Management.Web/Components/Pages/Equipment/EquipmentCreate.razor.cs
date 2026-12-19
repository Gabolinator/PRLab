using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Equipment;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public partial class EquipmentCreate
{
    protected override EntityFormMode Mode => EntityFormMode.Create;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        InitializeForm(EquipmentFormModel.Create());
    }

    protected override void DispatchSubmission(Guid requestId, EquipmentFormModel model) =>
        Dispatcher.Dispatch(new CreateEquipmentAction(requestId, EquipmentFormMapper.ToCreateDto(model)));
}
