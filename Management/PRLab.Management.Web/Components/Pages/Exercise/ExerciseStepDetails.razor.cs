using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public partial class ExerciseStepDetails
{
    [Parameter, EditorRequired] public ExerciseStepGetDTO Step { get; set; } = default!;
    [Parameter] public Guid ExerciseId { get; set; }
    [Parameter] public IReadOnlyCollection<MovementGetDTO> Movements { get; set; } = [];
    [Parameter] public IReadOnlyCollection<EquipmentGetDTO> Equipments { get; set; } = [];
    [Parameter] public IReadOnlyCollection<ExerciseGetDTO> Exercises { get; set; } = [];

    private string MovementHref(Guid id) => ManagementRoutes.Exercise.WithOrigin(ManagementRoutes.Movement.GetDetails(id), ExerciseId);
    private string MovementName(Guid id) => Movements.FirstOrDefault(item => item.Id == id)?.Name ?? id.ToString();
    private string EquipmentName(Guid id) => Equipments.FirstOrDefault(item => item.Id == id)?.Name ?? id.ToString();
    private string PositionName(Guid id) => Movements.FirstOrDefault(item => item.Id == Step.Movement.Id)?
        .ExecutionPositions?.FirstOrDefault(position => position.Id == id)?.Name ?? id.ToString();

    private string ReferenceText(LoadReferenceDTO reference) => reference.Kind switch
    {
        LoadReferenceKind.Exercise when reference.ExerciseId is { } id =>
            Exercises.FirstOrDefault(item => item.Id == id)?.Name ?? id.ToString(),
        LoadReferenceKind.Movement when reference.MovementId is { } id => MovementName(id),
        _ => reference.Name ?? reference.Kind.ToString()
    };

    private static string? LoadText(LoadTargetGetDTO? load) => load is null ? null :
        $"{load.Type} {load.Value} {load.Unit}".Trim();

    private static string? RestText(RestTargetGetDTO? rest) => rest is null ? null : rest.Policy switch
    {
        RestPolicy.Range => $"{rest.MinimumSeconds}–{rest.MaximumSeconds} seconds",
        RestPolicy.Fixed or RestPolicy.NoMoreThan or RestPolicy.AtLeast => $"{rest.Policy} {rest.Seconds} seconds",
        _ => rest.Policy.ToString()
    };

    private static string? PhaseText(RepPhaseExecutionDetailsDTO? phase) => phase is null ? null :
        $"{phase.Intent} {Seconds(phase.DurationSeconds)}".Trim();

    private static string Seconds(int? seconds) => seconds is { } value ? $"{value} seconds" : string.Empty;
}

