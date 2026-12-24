using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Workout;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutStepPrescriptionFields
{
    [Parameter, EditorRequired] public WorkoutStepPrescriptionPutDTO Prescription { get; set; } = default!;
    [Parameter] public ExerciseGetDTO? Exercise { get; set; }
    [Parameter] public RestTarget? SegmentRest { get; set; }

    // Step-level targets apply to the whole Exercise. Use Movement restrictions only for a single-Movement Exercise.
    private ExerciseStepGetDTO? InheritedStep => Exercise?.Blocks is { Count: 1 } steps ? steps.Single() : null;
    private MovementGetDTO? ReferencedMovement => InheritedStep is { } step
        ? Editor.Movements.FirstOrDefault(movement => movement.Id == step.Movement?.Id) : null;

    private IEnumerable<LateralityExecution?> SideOptions =>
        WorkoutFormValidation.AllowedSides(Prescription.WorkTarget?.Scope).Select(side => (LateralityExecution?)side)
            .Append(Prescription.SideExecution).Where(side => side.HasValue).Distinct();

    private static WorkPartitionPrescription NewPartition() => new()
    {
        Strategy = WorkPartitionStrategy.Repeated, RepeatCount = 1, RepeatDetails = new List<WorkRepeatPrescription>()
    };

    private static ICollection<WorkRepeatPrescription> RepeatDetails(WorkPartitionPrescription partition) =>
        partition.RepeatDetails ??= new List<WorkRepeatPrescription>();

    private static void ChangePartition(WorkPartitionPrescription partition, WorkPartitionStrategy strategy)
    {
        partition.Strategy = strategy;
        partition.RepeatCount = strategy == WorkPartitionStrategy.Repeated ? 1 : null;
        if (strategy != WorkPartitionStrategy.VariableRepeats) RepeatDetails(partition).Clear();
        if (strategy == WorkPartitionStrategy.Unbroken) partition.RestBetweenRepeats = null;
    }
}
