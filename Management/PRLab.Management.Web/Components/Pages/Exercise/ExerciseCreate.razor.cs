using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Store.Exercise;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public partial class ExerciseCreate
{
    protected override EntityFormMode Mode => EntityFormMode.Create;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        InitializeForm(new ExerciseFormModel());
    }

    protected override void DispatchSubmission(Guid requestId, ExerciseFormModel model) =>
        Dispatcher.Dispatch(new CreateExerciseAction(requestId, ExerciseMapper.ToCreateDto(model)));
}

