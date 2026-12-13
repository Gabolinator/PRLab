using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Exercise
{
    public void AddStepEquipmentConfiguration(
        ExerciseStepsId exerciseStepsId,
        EquipmentConfiguration configuration,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        step.AddEquipmentConfiguration(configuration);

        MarkUpdated(changedBy);
    }

    public void ChangeStepEquipmentConfiguration(
        ExerciseStepsId exerciseStepsId,
        EquipmentConfiguration configuration,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        if (step.ChangeEquipmentConfiguration(configuration))
        {
            MarkUpdated(changedBy);
        }
    }

    public void RemoveStepEquipmentConfiguration(
        ExerciseStepsId exerciseStepsId,
        EquipmentId equipmentId,
        User? changedBy = null)
    {
        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        if (step.RemoveEquipmentConfiguration(equipmentId))
        {
            MarkUpdated(changedBy);
        }
    }

    public void ReplaceStepEquipmentConfigurations(
        ExerciseStepsId exerciseStepsId,
        IReadOnlyCollection<EquipmentConfiguration> configurations,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(configurations);

        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        step.ReplaceEquipmentConfigurations(configurations);

        MarkUpdated(changedBy);
    }
}
