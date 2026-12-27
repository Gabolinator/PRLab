using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Prescription.Workout;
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
        if (configurations.Length > 0 || exercise.Steps.Any(step => step.AssistanceConfigurations.Count > 0))
        {
            var movementIds = exercise.Steps.Select(step => step.MovementId).Distinct().ToArray();
            var movements = await db.Movements.AsNoTracking()
                .Where(movement => movementIds.Contains(movement.Id))
                .Include(movement => movement.EquipmentRequirements)
                .ToDictionaryAsync(movement => movement.Id, ct);

            foreach (var step in exercise.Steps)
            {
                var movement = movements.GetValueOrDefault(step.MovementId);
                ExerciseEquipmentResolver.ValidateExerciseStep(step, movement);
                ExerciseAssistanceResolver.ValidateExerciseStep(step, movement);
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

        var assistanceTarget = workoutSteps.SelectMany(step => step.Prescription!.AssistanceOverrides)
            .Select(item => item.ExerciseStepId)
            .FirstOrDefault(removed.Contains);
        if (assistanceTarget.Value != Guid.Empty)
        {
            throw new InvalidOperationException($"Exercise step '{assistanceTarget}' is targeted by a workout assistance override and cannot be removed.");
        }
    }

    public static async Task ValidateWorkoutAsync(PRLabPgDBContext db, Workout workout, CancellationToken ct)
    {
        var steps = workout.Blocks
            .SelectMany(block => block.WorkoutBlock.Segments)
            .SelectMany(segment => segment.Steps)
            .Where(step => step.ExerciseId.HasValue && step.Prescription is not null)
            .ToArray();
        if (steps.Length == 0)
        {
            return;
        }

        var exerciseIds = steps.Select(step => step.ExerciseId!.Value).Distinct().ToArray();
        var overrideExerciseIds = steps.Where(step => HasOverrides(step.Prescription!))
            .Select(step => step.ExerciseId!.Value).Distinct().ToArray();
        var exercises = await db.Exercises.ForFullRead()
            .Where(exercise => exerciseIds.Contains(exercise.Id) &&
                (overrideExerciseIds.Contains(exercise.Id) || exercise.Steps.Any(step => step.SideExecution != null)))
            .ToDictionaryAsync(exercise => exercise.Id, ct);
        await ValidateEquipmentAsync(db, steps.SelectMany(step => step.Prescription!.EquipmentConfigurationOverrides)
            .Select(item => item.Configuration).ToArray(), ct);

        foreach (var step in steps)
        {
            var prescription = step.Prescription!;
            var hasOverrides = HasOverrides(prescription);
            var exercise = exercises.GetValueOrDefault(step.ExerciseId!.Value);
            if (exercise is null)
            {
                if (hasOverrides)
                {
                    throw new ArgumentException($"Exercise '{step.ExerciseId}' could not be found to validate workout overrides.");
                }

                continue;
            }

            ExerciseLateralityResolver.ValidatePrescription(exercise, prescription);
            MeasurementTargetResolver.Validate(exercise, prescription);
            if (!hasOverrides)
            {
                continue;
            }

            if (prescription.EquipmentConfigurationOverrides.Count > 0)
            {
                ExerciseEquipmentResolver.Resolve(exercise, prescription.EquipmentConfigurationOverrides);
            }

            ExerciseExecutionResolver.Validate(exercise, prescription.ExecutionOverrides);
            ExerciseAssistanceResolver.Resolve(exercise, prescription.AssistanceOverrides, prescription.EquipmentConfigurationOverrides);
        }
    }

    private static bool HasOverrides(WorkoutStepPrescription prescription) =>
        prescription.EquipmentConfigurationOverrides.Count > 0 || prescription.ExecutionOverrides.Count > 0 ||
        prescription.AssistanceOverrides.Count > 0 || prescription.MeasurementOverrides.Count > 0 ||
        prescription.Partition?.RepeatDetails.Any(repeat => repeat.MeasurementOverrides.Count > 0) == true;

    public static async Task ValidateWorkoutOverridesForExerciseAsync(
        PRLabPgDBContext db, Exercise exercise, CancellationToken ct, Movement? updatedMovement = null)
    {
        var query = db.Set<WorkoutBlockSegmentStep>()
            .AsNoTracking()
            .AsSplitQuery()
            .Where(step => step.ExerciseId == exercise.Id && step.Prescription != null);
        var hasIntrinsicAssistanceEquipment = exercise.Steps.Any(step =>
            step.AssistanceConfigurations.Any(configuration => configuration.EquipmentId.HasValue));
        if (updatedMovement is not null && !hasIntrinsicAssistanceEquipment)
        {
            query = query.Where(step => EF.Property<List<WorkoutAssistanceOverride>>(step, "assistanceOverrides").Any());
        }

        var steps = await query.ToListAsync(ct);
        foreach (var step in steps)
        {
            var prescription = step.Prescription!;
            if (updatedMovement is null)
            {
                try
                {
                    ExerciseLateralityResolver.ValidatePrescription(exercise, prescription);
                    MeasurementTargetResolver.Validate(exercise, prescription);
                    if (prescription.EquipmentConfigurationOverrides.Count > 0)
                    {
                        ExerciseEquipmentResolver.Resolve(exercise, prescription.EquipmentConfigurationOverrides);
                    }

                    ExerciseExecutionResolver.Validate(exercise, prescription.ExecutionOverrides);
                }
                catch (ArgumentException exception)
                {
                    throw new InvalidOperationException($"The exercise update conflicts with an existing workout override: {exception.Message}", exception);
                }
            }

            ExerciseAssistanceResolver.Resolve(
                exercise, prescription.AssistanceOverrides, prescription.EquipmentConfigurationOverrides, updatedMovement);
        }
    }

    public static async Task ValidateAssistanceForMovementAsync(PRLabPgDBContext db, Movement movement, CancellationToken ct)
    {
        if (!db.ChangeTracker.Entries<MovementEquipmentRequirement>().Any(entry => entry.Entity.MovementId == movement.Id &&
            entry.State is EntityState.Added or EntityState.Deleted or EntityState.Modified))
        {
            return;
        }

        var exercises = await db.Exercises.ForFullRead()
            .Where(exercise => exercise.Steps.Any(step => step.MovementId == movement.Id))
            .ToListAsync(ct);
        foreach (var exercise in exercises)
        {
            ExerciseAssistanceResolver.Resolve(exercise, updatedMovement: movement);
            await ValidateWorkoutOverridesForExerciseAsync(db, exercise, ct, movement);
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
