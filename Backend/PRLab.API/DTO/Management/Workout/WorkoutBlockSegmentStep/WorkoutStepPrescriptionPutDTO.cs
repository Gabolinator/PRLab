using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;

public sealed record WorkoutStepPrescriptionPutDTO
{
    public WorkTarget? WorkTarget { get; init; }
    public LoadTarget? LoadTarget { get; init; }
    public RestTarget? RestAfterStep { get; init; }
    public TimeConstraint? TimeConstraint { get; init; }
    public EstimatedDuration? EstimatedStepDuration { get; init; }
    public WorkIntentPrescription? IntentOverride { get; init; }
    public IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementOverride>? MeasurementOverrides { get; init; }
    public WorkPartitionPrescription? Partition { get; init; }
    public LateralityExecution? SideExecution { get; init; }
    public string? Notes { get; init; }
    [System.ComponentModel.Description("Omitted or null preserves overrides; an empty array clears them; a non-empty array replaces them.")]
    public IReadOnlyList<EquipmentConfigurationOverride>? EquipmentConfigurationOverrides { get; init; }
    [System.ComponentModel.Description("Omitted or null preserves overrides; an empty array clears them; a non-empty array replaces them.")]
    public IReadOnlyList<RepExecutionOverride>? ExecutionOverrides { get; init; }
    [System.ComponentModel.Description("Omitted or null preserves overrides; an empty array clears them; a non-empty array replaces them.")]
    public IReadOnlyList<WorkoutAssistanceOverride>? AssistanceOverrides { get; init; }
}


