using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Workout;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutCreate
{
    protected override EntityFormMode Mode => EntityFormMode.Create;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        InitializeForm(new WorkoutFormModel());
    }

    protected override void DispatchSubmission(Guid requestId, WorkoutFormModel model) =>
        Dispatcher.Dispatch(new CreateWorkoutAction(requestId, WorkoutMapper.ToCreateDto(model)));
}
