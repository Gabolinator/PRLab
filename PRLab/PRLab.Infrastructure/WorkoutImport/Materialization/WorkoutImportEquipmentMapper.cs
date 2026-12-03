using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

internal static class WorkoutImportEquipmentMapper
{
    public static IReadOnlyList<EquipmentConfigurationOverride> Resolve(
        WorkoutStepImportDraft step,
        Exercise exercise,
        EquipmentSeedCatalog catalog)
    {
        var overrides = new Dictionary<(ExerciseStepsId?, EquipmentId), EquipmentConfigurationOverride>();
        try
        {
            var intrinsic = ExerciseEquipmentResolver.Resolve(exercise);
            foreach (var draft in step.EquipmentConfigurations)
            {
                if (draft.AssociationIssue is { } issue)
                {
                    throw new ArgumentException(issue);
                }

                var equipment = FindEquipment(draft, catalog);
                var configuration = EquipmentConfiguration.New(
                    equipment.Id, draft.Quantity, ResolveMeasurement(draft), ResolveUsage(draft.Relation));
                configuration.ValidateFor(equipment);

                var candidates = intrinsic.Steps.Where(item => item.Configurations.Any(config => config.EquipmentId == equipment.Id) ||
                    item.UnresolvedRequiredGroups.Any(group => group.Contains(equipment.Id))).ToArray();
                var movementCandidates = exercise.Steps.Where(item => item.Movement?.EquipmentRequirements
                    .Any(requirement => requirement.EquipmentId == equipment.Id) == true).ToArray();
                var candidateIds = candidates.Select(item => item.ExerciseStepId)
                    .Concat(movementCandidates.Select(item => item.Id)).Distinct().ToArray();
                if (candidateIds.Length > 1)
                {
                    throw new ArgumentException($"'{equipment.Name}' matches multiple movement occurrences.");
                }

                var target = candidateIds.Length == 1 ? candidateIds[0] : (ExerciseStepsId?)null;
                if (target is null && exercise.Steps.Count > 1 && (configuration.Measurement is not null || configuration.Usage is not null))
                {
                    throw new ArgumentException($"'{equipment.Name}' has settings with no identifiable movement occurrence.");
                }

                var key = (target, equipment.Id);
                if (overrides.TryGetValue(key, out var previous))
                {
                    configuration = Combine(previous.Configuration, configuration, equipment.Name);
                }

                overrides[key] = new EquipmentConfigurationOverride(configuration, target);
            }

            var result = overrides.Values.Select(item =>
            {
                var inherited = intrinsic.Steps.SingleOrDefault(scope => scope.ExerciseStepId == item.ExerciseStepId)?
                    .Configurations.SingleOrDefault(configuration => configuration.EquipmentId == item.Configuration.EquipmentId);
                var delta = RemoveInheritedValues(item.Configuration, inherited);
                return inherited is not null && delta.Quantity is null && delta.Measurement is null && delta.Usage is null
                    ? null
                    : new EquipmentConfigurationOverride(delta, item.ExerciseStepId);
            }).OfType<EquipmentConfigurationOverride>().ToArray();
            ExerciseEquipmentResolver.Resolve(exercise, result);
            return result;
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Equipment for '{exercise.Name}' could not be resolved: {exception.Message}",
                exception);
        }
    }

    private static Equipment FindEquipment(WorkoutEquipmentConfigurationDraft draft, EquipmentSeedCatalog catalog)
    {
        if (draft.EquipmentId is { } id)
        {
            try
            {
                return catalog.GetRequiredById(id);
            }
            catch (InvalidOperationException exception)
            {
                throw new WorkoutImportMaterializationException(
                    WorkoutImportMaterializationIssueCode.EquipmentNotFound,
                    $"Equipment '{draft.Name}' ({id}) is missing from the catalog.", exception);
            }
        }

        return catalog.TryGetByName(draft.Name, out var equipment) && equipment is not null
            ? equipment
            : throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.EquipmentNotFound,
                $"Equipment '{draft.Name}' is missing from the catalog.");
    }

    private static EquipmentMeasurement? ResolveMeasurement(WorkoutEquipmentConfigurationDraft draft) =>
        (draft.Height, draft.HeightUnit) switch
        {
            (null, null) => null,
            ({ } height, { } unit) => EquipmentMeasurement.New(EquipmentConfigurationType.Height, height, unit),
            _ => throw new ArgumentException($"'{draft.Name}' requires an explicit supported height and unit.")
        };

    private static EquipmentUsage? ResolveUsage(WorkoutEquipmentRelation? relation) => relation switch
    {
        null => null,
        WorkoutEquipmentRelation.On => EquipmentUsage.On,
        _ => throw new ArgumentException($"Equipment relationship '{relation}' is unsupported.")
    };

    private static EquipmentConfiguration RemoveInheritedValues(EquipmentConfiguration configuration, EquipmentConfiguration? inherited) =>
        EquipmentConfiguration.New(configuration.EquipmentId,
            configuration.Quantity == inherited?.Quantity ? null : configuration.Quantity,
            configuration.Measurement == inherited?.Measurement ? null : configuration.Measurement,
            configuration.Usage == inherited?.Usage ? null : configuration.Usage);

    private static EquipmentConfiguration Combine(EquipmentConfiguration first, EquipmentConfiguration second, string name)
    {
        if (first.Quantity.HasValue && second.Quantity.HasValue && first.Quantity != second.Quantity ||
            first.Measurement is not null && second.Measurement is not null && first.Measurement != second.Measurement ||
            first.Usage.HasValue && second.Usage.HasValue && first.Usage != second.Usage)
        {
            throw new ArgumentException($"'{name}' has conflicting equipment settings.");
        }

        return first.Apply(second);
    }
}
