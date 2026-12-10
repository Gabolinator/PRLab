using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Policies;

public static class ExerciseEquipmentResolver
{
    public static EffectiveEquipmentConfiguration Resolve(
        Exercise exercise,
        IReadOnlyList<EquipmentConfigurationOverride>? overrides = null,
        Movement? updatedMovement = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        overrides ??= [];
        var stepIds = exercise.Steps.Select(step => step.Id).ToHashSet();
        if (overrides.Any(item => item.ExerciseStepId is { } id && !stepIds.Contains(id)))
        {
            throw new ArgumentException("An equipment override targets a step outside the selected exercise.", nameof(overrides));
        }

        var wide = overrides.Where(item => item.ExerciseStepId is null).Select(item => item.Configuration).ToArray();
        var usedWideEquipment = new HashSet<EquipmentId>();
        var steps = new List<EffectiveExerciseStepEquipment>();
        foreach (var step in exercise.Steps.OrderBy(step => step.Sequence))
        {
            var movement = updatedMovement?.Id == step.MovementId ? updatedMovement : step.Movement;
            var movementEquipment = movement?.EquipmentRequirements.Select(requirement => requirement.EquipmentId) ?? [];
            var stepEquipment = movementEquipment.Concat(step.EquipmentConfigurations.Select(item => item.EquipmentId)).ToHashSet();
            var applicable = wide.Where(item => exercise.Steps.Count == 1 || stepEquipment.Contains(item.EquipmentId)).ToArray();
            usedWideEquipment.UnionWith(applicable.Select(item => item.EquipmentId));
            var targeted = overrides.Where(item => item.ExerciseStepId == step.Id).Select(item => item.Configuration);
            steps.Add(ResolveStep(step, applicable, targeted, movement));
        }

        return new EffectiveEquipmentConfiguration(
            wide.Where(item => !usedWideEquipment.Contains(item.EquipmentId)).ToArray(),
            steps.AsReadOnly());
    }

    public static void ValidateExerciseStep(ExerciseSteps step, Movement? movement)
    {
        ResolveStep(step, [], [], movement);
    }

    internal static EffectiveExerciseStepEquipment ResolveStep(
        ExerciseSteps step,
        IEnumerable<EquipmentConfiguration> exerciseWide,
        IEnumerable<EquipmentConfiguration> targeted,
        Movement? movement = null)
    {
        var groups =
            (movement ?? step.Movement)?.EquipmentRequirements
                .Where(requirement => requirement.Kind == EquipmentRequirementKind.RequiredGroup)
                .GroupBy(requirement => requirement.GroupKey)
                .Select(group => group.Select(requirement => requirement.EquipmentId).Distinct().ToArray())
                .ToArray() ?? [];
        var configurations = step.EquipmentConfigurations.ToDictionary(item => item.EquipmentId);
        ApplyConfigurations(configurations, groups, exerciseWide);
        ApplyConfigurations(configurations, groups, targeted);

        var unresolved = new List<IReadOnlyList<EquipmentId>>();
        foreach (var group in groups)
        {
            if (group.Any(configurations.ContainsKey))
            {
                continue;
            }

            if (group.Length == 1)
            {
                configurations.Add(group[0], EquipmentConfiguration.New(group[0]));
            }
            else
            {
                unresolved.Add(group);
            }
        }

        return new EffectiveExerciseStepEquipment(step.Id, configurations.Values.ToArray(), unresolved.AsReadOnly());
    }

    private static void ApplyConfigurations(
        Dictionary<EquipmentId, EquipmentConfiguration> configurations,
        IReadOnlyList<EquipmentId[]> groups,
        IEnumerable<EquipmentConfiguration> overrides)
    {
        var supplied = overrides.ToDictionary(item => item.EquipmentId);
        foreach (var group in groups)
        {
            var selected = group.Where(supplied.ContainsKey).ToArray();
            if (selected.Length > 1 || selected.Length == 0 && group.Count(configurations.ContainsKey) > 1)
            {
                throw new ArgumentException("A required equipment group has conflicting selections.");
            }

            if (selected.Length == 0)
            {
                continue;
            }

            foreach (var alternative in group.Where(id => id != selected[0]))
            {
                if (configurations.TryGetValue(alternative, out var inherited) && inherited.IsQuantityFixed)
                {
                    throw new ArgumentException("An override cannot replace intrinsic equipment with another alternative.");
                }

                configurations.Remove(alternative);
            }
        }

        foreach (var configuration in supplied.Values)
        {
            configurations[configuration.EquipmentId] = configurations.TryGetValue(configuration.EquipmentId, out var inherited)
                ? inherited.Apply(configuration)
                : configuration;
        }
    }
}
