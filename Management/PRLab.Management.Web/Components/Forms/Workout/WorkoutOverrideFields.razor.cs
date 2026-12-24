using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutOverrideFields
{
    [Parameter, EditorRequired] public WorkoutStepPrescriptionPutDTO Prescription { get; set; } = default!;
    [Parameter] public ExerciseGetDTO? Exercise { get; set; }

    private ICollection<EquipmentConfigurationOverride> EquipmentOverrides =>
        Prescription.EquipmentConfigurationOverrides ??= new List<EquipmentConfigurationOverride>();
    private ICollection<RepExecutionOverride> ExecutionOverrides =>
        Prescription.ExecutionOverrides ??= new List<RepExecutionOverride>();
    private ICollection<WorkoutAssistanceOverride> AssistanceOverrides =>
        Prescription.AssistanceOverrides ??= new List<WorkoutAssistanceOverride>();

    private IEnumerable<(Guid Id, string Name)> EquipmentOptions => Editor.Equipment.Select(item => (item.Id, item.Name));
    private IEnumerable<(Guid Id, string Name)> ExerciseSteps => (Exercise?.Blocks ?? []).OrderBy(step => step.Sequence)
        .Select(step => (step.Id, $"{step.Sequence}. {step.Movement.Name}"));

    private static Guid? AsNullable(Guid id) => id == Guid.Empty ? null : id;
    private static EquipmentConfigurationOverride NewEquipment() => new() { Configuration = new() };
    private static RepExecutionOverride NewExecution() => new() { ExecutionDetails = new() };
    private static WorkoutAssistanceOverride NewAssistance() => new();
    private static RepPhaseExecutionDetails NewPhase() => new() { Intent = RepPhaseExecutionIntent.Controlled };
    private static ICollection<RepPositionExecutionDetails> Positions(RepExecutionOverride item) =>
        item.ExecutionDetails.PositionExecutions ??= new List<RepPositionExecutionDetails>();
    private static ICollection<AssistanceConfiguration> Configurations(WorkoutAssistanceOverride item) =>
        item.Configurations ??= new List<AssistanceConfiguration>();
    private static IReadOnlyList<EquipmentMeasurementUnit> MeasurementUnits(EquipmentConfigurationType type) =>
        new ExerciseEquipmentFormModel { MeasurementType = type }.Units;

    private IEnumerable<(Guid Id, string Name)> PositionOptions(Guid stepId, RepPositionExecutionIntent intent)
    {
        var movementId = Exercise?.Blocks.FirstOrDefault(step => step.Id == stepId)?.Movement.Id;
        var positions = Editor.Movements.FirstOrDefault(movement => movement.Id == movementId)?.ExecutionPositions ?? [];
        return positions.Where(position => intent == RepPositionExecutionIntent.Pause ? position.SupportsPause : position.SupportsIsometricHold)
            .Select(position => (position.Id, position.Name));
    }

    private IEnumerable<EquipmentConfigurationType> MeasurementTypes(EquipmentConfiguration item)
    {
        var supported = Editor.Equipment.FirstOrDefault(equipment => equipment.Id == item.EquipmentId)?.SupportedConfigurationTypes ?? [];
        return item.Measurement is { } measurement ? supported.Append(measurement.Type).Distinct() : supported;
    }

    private EquipmentMeasurement NewMeasurement(EquipmentConfiguration item)
    {
        var measurement = new EquipmentMeasurement { Value = 1 };
        ChangeMeasurement(measurement, MeasurementTypes(item).First());
        return measurement;
    }

    private static void ChangeEquipment(EquipmentConfiguration configuration, Guid? id)
    {
        if (configuration.EquipmentId == id) return;
        configuration.EquipmentId = id ?? Guid.Empty;
        configuration.Measurement = null;
    }

    private static void ChangeMeasurement(EquipmentMeasurement measurement, EquipmentConfigurationType type)
    {
        measurement.Type = type;
        measurement.Unit = MeasurementUnits(type).First();
    }

    private static void ChangeExecutionStep(RepExecutionOverride item, Guid? id)
    {
        if (item.ExerciseStepId == id) return;
        item.ExerciseStepId = id ?? Guid.Empty;
        Positions(item).Clear();
    }

    private static void ChangePositionIntent(RepPositionExecutionDetails position, RepPositionExecutionIntent intent)
    {
        position.Intent = intent;
        position.PositionId = Guid.Empty;
    }

    private static void ChangeMechanism(AssistanceConfiguration item, AssistanceMechanism mechanism)
    {
        item.Mechanism = mechanism;
        if (mechanism == AssistanceMechanism.Partner) item.EquipmentId = null;
    }

    private void ChangeEffect(AssistanceConfiguration item, AssistanceEffect effect, bool enabled)
    {
        item.Effect = enabled ? item.Effect | effect : item.Effect & ~effect;
        Notify();
    }
}
