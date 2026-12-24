using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Formatting;
using PRLab.Management.Web.Common.Navigation;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutPrescriptionOverrides
{
    [Parameter, EditorRequired] public WorkoutStepPrescription Prescription { get; set; } = default!;
    [Parameter] public ExerciseGetDTO? Exercise { get; set; }
    [Parameter] public RestTarget? SegmentRest { get; set; }
    [Parameter] public Guid WorkoutId { get; set; }
    [Parameter] public IReadOnlyCollection<MovementGetDTO> Movements { get; set; } = [];
    [Parameter] public IReadOnlyCollection<EquipmentGetDTO> Equipment { get; set; } = [];

    private bool HasOverrides => WorkoutPrescriptionText.Prescription(Prescription).Any(field => !string.IsNullOrWhiteSpace(field.Value))
        || Prescription.EquipmentConfigurationOverrides is { Count: > 0 }
        || Prescription.ExecutionOverrides is { Count: > 0 }
        || Prescription.AssistanceOverrides is { Count: > 0 };

    private bool MatchesSegmentRest => SegmentRest is { } segment && Prescription.RestAfterStep is { } saved &&
        segment.Policy == saved.Policy && segment.Seconds == saved.Seconds &&
        segment.MinimumSeconds == saved.MinimumSeconds && segment.MaximumSeconds == saved.MaximumSeconds;

    private string EquipmentHref(Guid id) => ManagementRoutes.Workout.WithOrigin(ManagementRoutes.Equipment.GetDetails(id), WorkoutId);
    private string EquipmentName(Guid id) => PrescriptionLookup.EquipmentName(Equipment, id);

    private string PositionName(Guid exerciseStepId, Guid positionId)
    {
        var movementId = Exercise?.Blocks?.FirstOrDefault(step => step.Id == exerciseStepId)?.Movement?.Id;
        return PrescriptionLookup.PositionName(Movements, movementId, positionId);
    }
}
