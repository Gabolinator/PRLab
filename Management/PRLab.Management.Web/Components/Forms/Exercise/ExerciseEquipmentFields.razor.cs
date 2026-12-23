using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Exercise;

public partial class ExerciseEquipmentFields
{
    [Parameter, EditorRequired] public ExerciseStepFormModel Model { get; set; } = default!;
    [Parameter] public MovementGetDTO? Movement { get; set; }
    [Parameter] public IReadOnlyCollection<EquipmentGetDTO> Equipments { get; set; } = [];
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }

    private string EquipmentName(Guid id) => Equipments.FirstOrDefault(item => item.Id == id)?.Name ?? id.ToString();

    private IEnumerable<Guid> AssistanceEquipmentIds(ExerciseAssistanceFormModel item) =>
        Model.EffectiveEquipmentIds(Movement).Concat(item.EquipmentId is { } id ? [id] : [])
            .Distinct().OrderBy(EquipmentName);

    private IEnumerable<EquipmentConfigurationType> MeasurementTypes(ExerciseEquipmentFormModel item)
    {
        var equipment = Equipments.FirstOrDefault(equipment => equipment.Id == item.EquipmentId);
        return equipment?.SupportedConfigurationTypes ?? (item.MeasurementType is { } type ? [type] : []);
    }

    private Task ChangeEquipment(ExerciseEquipmentFormModel item, Guid? id)
    {
        item.EquipmentId = id;
        if (item.MeasurementType is { } type && !MeasurementTypes(item).Contains(type))
        {
            return ChangeMeasurement(item, null);
        }

        return Notify();
    }

    private Task ChangeMeasurement(ExerciseEquipmentFormModel item, EquipmentConfigurationType? type)
    {
        item.MeasurementType = type;
        item.MeasurementValue = null;
        item.MeasurementUnit = item.Units.Count > 0 ? item.Units[0] : null;
        return Notify();
    }

    private Task ChangeMechanism(ExerciseAssistanceFormModel item, AssistanceMechanism mechanism)
    {
        item.Mechanism = mechanism;
        if (mechanism == AssistanceMechanism.Partner) item.EquipmentId = null;
        return Notify();
    }

    private Task ChangeEffect(ExerciseAssistanceFormModel item, AssistanceEffect effect, bool enabled)
    {
        item.Effect = enabled ? item.Effect | effect : item.Effect & ~effect;
        return Notify();
    }

    private Task AddEquipment() { Model.Equipment.Add(new()); return Notify(); }
    private Task RemoveEquipment(ExerciseEquipmentFormModel item) { Model.Equipment.Remove(item); return Notify(); }
    private Task AddAssistance() { Model.Assistance.Add(new()); return Notify(); }
    private Task RemoveAssistance(ExerciseAssistanceFormModel item) { Model.Assistance.Remove(item); return Notify(); }
    private Task Notify() => OnChanged.InvokeAsync();
}


