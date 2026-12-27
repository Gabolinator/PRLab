using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Domain.Model.Value.WorkoutStructure;

public static class WorkoutStructureCopy
{
    public static WorkIntentPrescription? CopyIntent(WorkIntentPrescription? intent) => intent is null ? null :
        WorkIntentPrescription.New(intent.WorkIntent, intent.MeasurementTargets);

    public static WorkoutStepPrescription CopyPrescription(WorkoutStepPrescription source,
        IReadOnlyList<EquipmentConfigurationOverride>? equipment = null, IReadOnlyList<RepExecutionOverride>? execution = null,
        IReadOnlyList<WorkoutAssistanceOverride>? assistance = null,
        IReadOnlyList<MeasurementOverride>? measurements = null,
        WorkPartitionPrescription? previousPartition = null) =>
        WorkoutStepPrescription.New(
            source.WorkTarget is { } work ? work with { } : null, CopyLoad(source.LoadTarget),
            source.RestAfterStep is { } rest ? rest with { } : null,
            source.TimeConstraint is { } time ? time with { } : null,
            source.EstimatedStepDuration is { } duration ? duration with { } : null,
            source.Partition is { } partition ? partition with
            {
                RestBetweenRepeats = partition.RestBetweenRepeats is { } between ? between with { } : null,
                RepeatDetails = partition.RepeatDetails.Select(repeat => WorkRepeatPrescription.New(
                    repeat.Sequence, repeat.WorkTarget is { } target ? target with { } : null,
                    CopyLoad(repeat.LoadTarget), repeat.MeasurementOverridesSpecified
                        ? repeat.MeasurementOverrides
                        : previousPartition?.RepeatDetails.SingleOrDefault(previous => previous.Sequence == repeat.Sequence)?.MeasurementOverrides
                            ?? repeat.MeasurementOverrides,
                    repeat.RestAfterRepeat is { } repeatRest ? repeatRest with { } : null, repeat.Notes)).ToArray()
            } : null,
            CopyIntent(source.IntentOverride), source.SideExecution, source.Notes,
            (equipment ?? source.EquipmentConfigurationOverrides).Select(item => new EquipmentConfigurationOverride(
                EquipmentConfiguration.New(item.Configuration.EquipmentId, item.Configuration.Quantity,
                    item.Configuration.Measurement is { } measurement ? measurement with { } : null,
                    item.Configuration.Usage, item.Configuration.IsQuantityFixed), item.ExerciseStepId)).ToArray(),
            execution ?? source.ExecutionOverrides, assistance ?? source.AssistanceOverrides, measurements ?? source.MeasurementOverrides);

    private static LoadTarget? CopyLoad(LoadTarget? load) => load is null ? null :
        LoadTarget.New(load.Value, load.Type, load.Unit, load.LoadReference is { } reference ? reference with { } : null, load.ReferenceRepMax);
}
