using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Exercise;

public partial class ExerciseRestFields
{
    [Parameter, EditorRequired] public ExerciseRestFormModel Model { get; set; } = default!;
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }
    private Task Notify() => OnChanged.InvokeAsync();
}
