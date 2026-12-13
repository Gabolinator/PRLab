using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Domain.Policies;

public static class ExerciseAssistanceResolver
{
    public static IReadOnlyDictionary<ExerciseStepsId, IReadOnlyList<AssistanceConfiguration>> Resolve(
        Exercise exercise,
        IReadOnlyList<WorkoutAssistanceOverride>? assistanceOverrides = null,
        IReadOnlyList<EquipmentConfigurationOverride>? equipmentOverrides = null,
        Movement? updatedMovement = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        var replacements = new Dictionary<ExerciseStepsId, IReadOnlyList<AssistanceConfiguration>>();
        foreach (var item in assistanceOverrides ?? [])
        {
            ArgumentNullException.ThrowIfNull(item);
            if (!exercise.Steps.Any(step => step.Id == item.ExerciseStepId) ||
                !replacements.TryAdd(item.ExerciseStepId, item.Configurations))
            {
                throw new ArgumentException($"Invalid or duplicate assistance target '{item.ExerciseStepId}'.", nameof(assistanceOverrides));
            }
        }

        var effective = exercise.Steps.ToDictionary(
            step => step.Id,
            step => replacements.GetValueOrDefault(step.Id) ?? step.AssistanceConfigurations);
        if (effective.Values.Any(configurations => configurations.Any(configuration => configuration.EquipmentId.HasValue)))
        {
            var equipment = ExerciseEquipmentResolver.Resolve(exercise, equipmentOverrides, updatedMovement);
            foreach (var step in equipment.Steps)
            {
                ValidateEquipment(effective[step.ExerciseStepId], step.Configurations);
            }
        }

        return effective;
    }

    public static void ValidateExerciseStep(ExerciseSteps step, Movement? movement)
    {
        if (!step.AssistanceConfigurations.Any(configuration => configuration.EquipmentId.HasValue))
        {
            return;
        }

        var equipment = ExerciseEquipmentResolver.ResolveStep(step, [], [], movement);
        ValidateEquipment(step.AssistanceConfigurations, equipment.Configurations);
    }

    private static void ValidateEquipment(
        IEnumerable<AssistanceConfiguration> assistance,
        IReadOnlyCollection<EquipmentConfiguration> equipment)
    {
        foreach (var configuration in assistance)
        {
            if (configuration.EquipmentId is { } id && !equipment.Any(item => item.EquipmentId == id))
            {
                throw new ArgumentException($"Assistance equipment '{id}' is absent from the effective equipment for its exercise step.");
            }
        }
    }
}
