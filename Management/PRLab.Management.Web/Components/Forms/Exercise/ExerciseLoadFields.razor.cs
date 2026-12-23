using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Models.Forms.Movement;

namespace PRLab.Management.Web.Components.Forms.Exercise;

public partial class ExerciseLoadFields
{
    [Parameter, EditorRequired] public ExerciseLoadFormModel Model { get; set; } = default!;
    [Parameter] public IReadOnlyCollection<LoadTargetType> AllowedTypes { get; set; } = [];
    [Parameter] public IReadOnlyCollection<MovementGetDTO> Movements { get; set; } = [];
    [Parameter] public IReadOnlyCollection<ExerciseGetDTO> Exercises { get; set; } = [];
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }

    private IEnumerable<MovementReference> ReferenceOptions => (Model.ReferenceKind == LoadReferenceKind.Exercise
        ? Exercises.Select(item => new MovementReference(item.Id, item.Name))
        : Movements.Select(item => new MovementReference(item.Id, item.Name))).OrderBy(item => item.Name);

    private Task ChangeType(LoadTargetType type)
    {
        Model.ChangeType(type);
        return Notify();
    }

    private Task ChangeReferenceKind(LoadReferenceKind? kind)
    {
        Model.ReferenceKind = kind;
        Model.ReferenceId = null;
        Model.ReferenceName = null;
        return Notify();
    }

    private Task Notify() => OnChanged.InvokeAsync();
}
