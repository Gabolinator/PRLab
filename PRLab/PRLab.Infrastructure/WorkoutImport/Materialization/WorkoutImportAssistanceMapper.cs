using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Policies;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

internal static class WorkoutImportAssistanceMapper
{
    public static IReadOnlyList<WorkoutAssistanceOverride> Resolve(
        WorkoutStepImportDraft draft,
        Exercise exercise,
        EquipmentSeedCatalog equipment,
        IReadOnlyList<EquipmentConfigurationOverride> equipmentOverrides)
    {
        try
        {
            var overrides = CreateOverrides(draft.AssistanceRequirements, exercise, equipment);
            ExerciseAssistanceResolver.Resolve(exercise, overrides, equipmentOverrides);
            return overrides;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            var sources = draft.AssistanceRequirements
                .Select(item => item.ContactSource ?? item.Origin.Source)
                .Select(source => $"{source.Reference}: '{source.Text}'")
                .Distinct();
            throw WorkoutImportMaterializationException.InvalidPrescription(
                $"Assistance for '{exercise.Name}' could not be resolved ({string.Join(", ", sources)}). {exception.Message}", exception);
        }
    }

    private static IReadOnlyList<WorkoutAssistanceOverride> CreateOverrides(
        IReadOnlyList<WorkoutAssistanceSemantic> requirements,
        Exercise exercise,
        EquipmentSeedCatalog equipment)
    {
        if (requirements.Count == 0)
        {
            return [];
        }

        if (exercise.Steps.ToArray() is not [var step])
        {
            throw new ArgumentException("The assistance qualifier must identify one internal exercise step.");
        }

        var configurations = requirements.Select(requirement => CreateConfiguration(requirement, equipment)).Distinct().ToArray();
        var replacement = new WorkoutAssistanceOverride(step.Id, configurations);
        return replacement.Configurations.SequenceEqual(step.AssistanceConfigurations) ? [] : [replacement];
    }

    private static AssistanceConfiguration CreateConfiguration(WorkoutAssistanceSemantic requirement, EquipmentSeedCatalog equipment)
    {
        if (requirement.AssociationIssue is { } issue)
        {
            throw new ArgumentException(issue);
        }

        EquipmentId? equipmentId = null;
        if (requirement.SupportEquipment is { } support)
        {
            equipmentId = support.EquipmentId ?? equipment.GetRequiredByName(support.Name).Id;
        }

        var contact = requirement.ContactSource?.Text.Trim();
        var instructions = string.IsNullOrEmpty(contact) ? null : char.ToUpperInvariant(contact[0]) + contact[1..];
        return AssistanceConfiguration.New(requirement.Mechanism, requirement.Effect, equipmentId, instructions);
    }
}
