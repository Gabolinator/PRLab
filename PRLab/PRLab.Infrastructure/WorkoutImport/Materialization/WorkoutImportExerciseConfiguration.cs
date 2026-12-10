using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

internal static class WorkoutImportExerciseConfiguration
{
    public static void Validate(
        WorkoutStepImportDraft step,
        Exercise exercise,
        EquipmentSeedCatalog equipmentCatalog)
    {
        ValidateTechnique(step, exercise);
        ValidateWorkoutSpecificConfiguration(step, exercise, equipmentCatalog);
    }

    private static void ValidateWorkoutSpecificConfiguration(
        WorkoutStepImportDraft step,
        Exercise exercise,
        EquipmentSeedCatalog equipmentCatalog)
    {
        var unsupported = new List<string>();
        if (step.Execution?.Pause is { } pause && !HasIntrinsicPause(exercise, pause))
        {
            unsupported.Add(pause.Position is { } position ? $"pause at {position}" : "pause with unspecified position");
        }

        if (step.Execution?.Hold is { } hold && !HasIntrinsicHold(exercise, hold))
        {
            unsupported.Add($"{hold.DurationSeconds}s hold ({hold.Scope} scope)");
        }

        foreach (var attribute in step.Attributes)
        {
            if (!IsRepresented(attribute, step, exercise, equipmentCatalog))
            {
                unsupported.Add($"{attribute.Type} = {attribute.Value}");
            }
        }

        if (unsupported.Count > 0)
        {
            throw WorkoutImportMaterializationException.NotImplemented(
                $"'{exercise.Name}' requires workout-specific execution or configuration that cannot be represented: " +
                $"{string.Join(", ", unsupported)}.");
        }
    }

    private static bool IsRepresented(
        WorkoutImportAttributeAssignment attribute,
        WorkoutStepImportDraft step,
        Exercise exercise,
        EquipmentSeedCatalog equipmentCatalog) =>
        attribute.Type switch
        {
            WorkoutImportAttributeType.AddedLoad => true,
            WorkoutImportAttributeType.DistanceUnit => step.Work?.TargetType == WorkTargetType.DistanceMeters,
            WorkoutImportAttributeType.Technique => true,
            WorkoutImportAttributeType.MovementQuality when attribute.Value.Equals("Paused", StringComparison.OrdinalIgnoreCase) =>
                step.Execution?.Pause is not null,
            WorkoutImportAttributeType.PausePosition => step.Execution?.Pause?.Position?.ToString()
                .Equals(attribute.Value, StringComparison.OrdinalIgnoreCase) == true,
            WorkoutImportAttributeType.Equipment or WorkoutImportAttributeType.EquipmentQuantity or
                WorkoutImportAttributeType.EquipmentHeight or WorkoutImportAttributeType.EquipmentUnit or
                WorkoutImportAttributeType.EquipmentRelation when step.EquipmentConfigurations.Count > 0 => true,
            WorkoutImportAttributeType.Equipment =>
                equipmentCatalog.TryGetByName(attribute.Value, out var equipment) && equipment is not null &&
                RequiresEquipment(exercise, equipment.Id),
            _ => false
        };

    private static void ValidateTechnique(WorkoutStepImportDraft step, Exercise exercise)
    {
        var requirements = step.TechniqueRequirements.Count > 0
            ? step.TechniqueRequirements.Select(item => (item.Technique, item.RequiredTechnique))
            : step.Attributes.Where(item => item.Type == WorkoutImportAttributeType.Technique)
                .Select(item => (Technique: item.Value, RequiredTechnique: WorkoutTechniqueSemantic.ParseTechnique(item.Value)));
        foreach (var (text, technique) in requirements.Distinct())
        {
            if (technique is { } required && exercise.HasTechnique(required))
            {
                continue;
            }

            var movements = exercise.Steps.Select(item => item.Movement).OfType<Movement>().ToArray();
            var detail = technique is null
                ? $"Unknown source technique '{text}'."
                : movements.Length != exercise.Steps.Count || movements.Length == 0 || movements.All(item => item.Technique is null)
                    ? "Catalog movement technique is unspecified."
                    : movements.Length > 1 && movements.Select(item => item.Technique).Distinct().Skip(1).Any()
                        ? "The exercise contains different movement techniques and the source does not identify an internal movement occurrence."
                        : $"Selected movement: {string.Join(", ", movements.Select(item => $"{item.Name} ({item.Technique?.ToString() ?? "unspecified"})"))}. No compatible exercise variant was resolved.";
            throw WorkoutImportMaterializationException.InvalidPrescription(
                $"'{exercise.Name}' requires technique '{text}' in '{step.SourceText}'. {detail}");
        }
    }

    private static bool RequiresEquipment(Exercise exercise, EquipmentId equipmentId) =>
        exercise.Steps.Any(step => step.Movement?.EquipmentRequirements
            .Where(requirement => requirement.Kind == EquipmentRequirementKind.RequiredGroup)
            .GroupBy(requirement => requirement.GroupKey)
            .Any(group => group.All(requirement => requirement.EquipmentId == equipmentId)) == true);

    private static bool HasIntrinsicPause(Exercise exercise, WorkoutPauseImportDraft pause) =>
        pause.Scope is WorkoutExecutionScope.Exercise or WorkoutExecutionScope.Rep &&
        SatisfiesPositionExecution(exercise, pause.Position, RepPositionExecutionIntent.Pause, pause.DurationSeconds);

    private static bool HasIntrinsicHold(Exercise exercise, WorkoutHoldImportDraft hold) =>
        hold.Scope == WorkoutExecutionScope.Rep &&
        SatisfiesPositionExecution(exercise, hold.Position, RepPositionExecutionIntent.IsometricHold, hold.DurationSeconds);

    private static bool SatisfiesPositionExecution(
        Exercise exercise,
        WorkoutPausePosition? position,
        RepPositionExecutionIntent intent,
        int? duration)
    {
        if (position is null || exercise.Steps.Count == 0)
        {
            return false;
        }

        var positionName = position.ToString();
        return exercise.Steps.All(step => step.ExecutionDetails.PositionExecutions.Any(execution =>
            execution.Intent == intent &&
            (duration is null || execution.DurationSeconds == duration) &&
            string.Equals(step.Movement?.GetExecutionPosition(execution.PositionId)?.Name,
                positionName, StringComparison.OrdinalIgnoreCase)));
    }
}