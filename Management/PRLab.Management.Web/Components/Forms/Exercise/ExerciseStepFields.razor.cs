using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Models.Forms.Movement;

namespace PRLab.Management.Web.Components.Forms.Exercise;

public partial class ExerciseStepFields
{
    [Parameter, EditorRequired] public ExerciseStepFormModel Model { get; set; } = default!;
    [Parameter] public IReadOnlyCollection<MovementGetDTO> Movements { get; set; } = [];
    [Parameter] public IReadOnlyCollection<EquipmentGetDTO> Equipments { get; set; } = [];
    [Parameter] public IReadOnlyCollection<ExerciseGetDTO> Exercises { get; set; } = [];
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }

    private MovementGetDTO? SelectedMovement => Movements.FirstOrDefault(movement => movement.Id == Model.Movement?.Id);
    private IEnumerable<WorkTargetType> WorkTypes => (SelectedMovement?.AllowedWorkTargetTypes is { Count: > 0 } types
        ? types : Enum.GetValues<WorkTargetType>()).Append(Model.TargetType).Where(type => type != WorkTargetType.Unspecified).Distinct();
    private IReadOnlyCollection<LoadTargetType> LoadTypes => (SelectedMovement?.AllowedLoadTargetTypes is { Count: > 0 } types
        ? types : Enum.GetValues<LoadTargetType>()).Append(LoadTargetType.None).Append(Model.Load.Type).Distinct().ToArray();

    private static string ReferenceName(MovementReference? reference) => reference?.Name ?? string.Empty;

    private Task<IEnumerable<MovementReference>> SearchMovements(string? search, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var term = StringNormalization.NormalizeOptionalText(search) ?? string.Empty;
        return Task.FromResult<IEnumerable<MovementReference>>(Movements.Where(movement =>
            movement.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (movement.Aliases ?? []).Any(alias => alias.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(movement => movement.Name).Select(movement => new MovementReference(movement.Id, movement.Name)).ToArray());
    }

    private async Task ChangeMovement(MovementReference? movement)
    {
        if (movement?.Id != Model.Movement?.Id)
        {
            Model.Movement = movement;
            Model.Positions.Clear();
            if (SelectedMovement is { } selected)
            {
                if (selected.AllowedWorkTargetTypes?.Contains(Model.TargetType) == false)
                    Model.TargetType = selected.DefaultWorkTargetType;
                if (selected.AllowedLoadTargetTypes is { Count: > 0 } loads && !loads.Contains(Model.Load.Type))
                    Model.Load.ChangeType(LoadTargetType.None);
            }
        }

        await Notify();
    }

    private Task Notify()
    {
        if (Model.SideExecution is { } side && !Model.AllowedSides(SelectedMovement).Contains(side))
        {
            Model.SideExecution = null;
        }

        return OnChanged.InvokeAsync();
    }
}

