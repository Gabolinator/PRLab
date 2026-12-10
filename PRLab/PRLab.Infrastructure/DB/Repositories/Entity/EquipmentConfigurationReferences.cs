using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.Infrastructure.DB.Repositories.Entity;

internal static class EquipmentConfigurationReferences
{
    public static async Task ValidateExerciseAsync(PRLabPgDBContext db, Exercise exercise, CancellationToken ct)
    {
        var configurations = exercise.Steps.SelectMany(step => step.EquipmentConfigurations).ToArray();
        await ValidateEquipmentAsync(db, configurations, ct);
        if (configurations.Length > 0)
        {
            var movementIds = exercise.Steps.Select(step => step.MovementId).Distinct().ToArray();
            var movements = await db.Movements.AsNoTracking()
                .Where(movement => movementIds.Contains(movement.Id))
                .Include(movement => movement.EquipmentRequirements)
                .ToDictionaryAsync(movement => movement.Id, ct);

            foreach (var step in exercise.Steps)
            {
                ExerciseEquipmentResolver.ValidateExerciseStep(step, movements.GetValueOrDefault(step.MovementId));
            }
        }
    }

    public static async Task ValidateRemovedExerciseStepsAsync(PRLabPgDBContext db, Exercise exercise, CancellationToken ct)
    {
        var removed = db.ChangeTracker.Entries<ExerciseSteps>()
            .Where(entry => entry.State == EntityState.Deleted && entry.Entity.ExerciseId == exercise.Id)
            .Select(entry => entry.Entity.Id)
            .ToHashSet();
        if (removed.Count == 0)
        {
            return;
        }

        var workoutSteps = await db.Set<WorkoutBlockSegmentStep>().AsNoTracking()
            .Where(step => step.ExerciseId == exercise.Id && step.Prescription != null)
            .ToListAsync(ct);
        var referenced = workoutSteps.SelectMany(step => step.Prescription!.EquipmentConfigurationOverrides)
            .Select(item => item.ExerciseStepId)
            .OfType<PRLab.Domain.Model.Value.Identifier.ExerciseStepsId>()
            .FirstOrDefault(removed.Contains);
        if (referenced.Value != Guid.Empty)
        {
            throw new InvalidOperationException($"Exercise step '{referenced}' is targeted by a workout equipment override and cannot be removed.");
        }

        var executionTarget = workoutSteps.SelectMany(step => step.Prescription!.ExecutionOverrides)
            .Select(item => item.ExerciseStepId)
            .FirstOrDefault(removed.Contains);
        if (executionTarget.Value != Guid.Empty)
        {
            throw new InvalidOperationException($"Exercise step '{executionTarget}' is targeted by a workout execution override and cannot be removed.");
        }
    }

    public static async Task ValidateWorkoutAsync(PRLabPgDBContext db, Workout workout, CancellationToken ct)
    {
        var steps = workout.Blocks
            .SelectMany(block => block.WorkoutBlock.Segments)
            .SelectMany(segment => segment.Steps)
            .Where(step => step.Prescription is { } prescription &&
                (prescription.EquipmentConfigurationOverrides.Count > 0 || prescription.ExecutionOverrides.Count > 0))
            .ToArray();
        if (steps.Length == 0)
        {
            return;
        }

        var exerciseIds = steps.Select(step => step.ExerciseId!.Value).Distinct().ToArray();
        var exercises = await db.Exercises.ForFullRead()
            .Where(exercise => exerciseIds.Contains(exercise.Id))
            .ToDictionaryAsync(exercise => exercise.Id, ct);
        await ValidateEquipmentAsync(db, steps.SelectMany(step => step.Prescription!.EquipmentConfigurationOverrides)
            .Select(item => item.Configuration).ToArray(), ct);

        foreach (var step in steps)
        {
            var exercise = exercises.GetValueOrDefault(step.ExerciseId!.Value)
                ?? throw new ArgumentException($"Exercise '{step.ExerciseId}' could not be found to validate workout overrides.");
            var prescription = step.Prescription!;
            if (prescription.EquipmentConfigurationOverrides.Count > 0)
            {
                ExerciseEquipmentResolver.Resolve(exercise, prescription.EquipmentConfigurationOverrides);
            }

            ExerciseExecutionResolver.Validate(exercise, prescription.ExecutionOverrides);
        }
    }

    private static async Task ValidateEquipmentAsync(
        PRLabPgDBContext db,
        IReadOnlyList<EquipmentConfiguration> configurations,
        CancellationToken ct)
    {
        if (configurations.Count == 0)
        {
            return;
        }

        var ids = configurations.Select(configuration => configuration.EquipmentId).Distinct().ToArray();
        var equipmentById = await db.Equipments.AsNoTracking()
            .Where(equipment => ids.Contains(equipment.Id) && !equipment.Audit.IsDeleted)
            .ToDictionaryAsync(equipment => equipment.Id, ct);
        foreach (var configuration in configurations)
        {
            var equipment = equipmentById.GetValueOrDefault(configuration.EquipmentId)
                ?? throw new ArgumentException($"Equipment '{configuration.EquipmentId}' could not be found.");
            configuration.ValidateFor(equipment);
        }
    }
}
