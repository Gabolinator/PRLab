using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Models.Forms.Workout;

namespace PRLab.Management.Web.Components.Forms.Workout;

public abstract class WorkoutEditorComponent : ComponentBase
{
    [CascadingParameter] protected WorkoutEditorContext Editor { get; set; } = default!;

    protected bool Disabled => Editor.Disabled;
    protected void Notify() => Editor.Notify();
}
