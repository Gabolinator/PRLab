using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.Infrastructure.DB.Repositories.Entity;

public sealed class ExerciseRepository(
    PRLabPgDBContext db) : IExerciseRepository
{
    public async Task<Exercise?> GetByIdAsync(
        ExerciseId id,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyId(
            id,
            nameof(id));

        return await BaseExerciseReadQuery()
            .FirstOrDefaultAsync(
                exercise => exercise.Id == id,
                ct);
    }

    public async Task<Exercise?> GetTrackedByIdAsync(
        ExerciseId id,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyId(
            id,
            nameof(id));

        return await BaseExerciseWriteQuery()
            .WithAliases()
            .FirstOrDefaultAsync(
                exercise => exercise.Id == id,
                ct);
    }

    public async Task<Exercise?> GetByNameAsync(
        string name,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyName(name, nameof(name));
        var nameKey = FormatingUtilities.NormalizeNameKey(name);
        var query = BaseExerciseReadQuery();
        var canonical = await query.FirstOrDefaultAsync(exercise => exercise.NameKey == nameKey, ct);
        if (canonical is not null)
        {
            return canonical;
        }

        var aliasMatches = await query
            .Where(exercise => exercise.Aliases.Any(relation => relation.AliasValueKey == nameKey))
            .Take(2)
            .ToListAsync(ct);

        return aliasMatches.Count == 1 ? aliasMatches[0] : null;
    }

    public async Task<IReadOnlyCollection<Exercise>> ListAsync(
        CancellationToken ct)
    {
        return await BaseExerciseReadQuery()
            .OrderBy(exercise => exercise.Name)
            .ToListAsync(ct);
    }

    public Task<IReadOnlyCollection<Exercise>> ListWithAliasesAsync(CancellationToken ct) =>
        ListAsync(ct);

    public async Task<IReadOnlyCollection<Exercise>> ListByMovementAsync(
        MovementId movementId,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyId(
            movementId,
            nameof(movementId));

        return await BaseExerciseReadQuery()
            .Where(exercise =>
                exercise.Steps.Any(
                    exerciseStep =>
                        exerciseStep.MovementId == movementId))
            .OrderBy(exercise => exercise.Name)
            .ToListAsync(ct);
    }

    public async Task<Exercise> CreateAsync(
        Exercise exercise,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        DomainGuard.NotEmptyId(
            exercise.Id,
            nameof(exercise.Id));

        if (exercise.Steps.Count == 0)
        {
            throw new ArgumentException("An exercise must contain at least one step.", nameof(exercise));
        }

        await EquipmentConfigurationReferences.ValidateExerciseAsync(db, exercise, ct);
        await db.Exercises.AddAsync(
            exercise,
            ct);

        await LoadMissingStepMovementsAsync(db, exercise, ct);
        await db.SaveChangesAsync(ct);

        return exercise;
    }

    public async Task<Exercise> UpdateAsync(
        Exercise exercise,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        DomainGuard.NotEmptyId(
            exercise.Id,
            nameof(exercise.Id));

        if (db.Entry(exercise).State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                "Exercise must be loaded with GetTrackedByIdAsync " +
                "before it can be updated.");
        }

        await EquipmentConfigurationReferences.ValidateRemovedExerciseStepsAsync(db, exercise, ct);
        await EquipmentConfigurationReferences.ValidateExerciseAsync(db, exercise, ct);
        await LoadMissingStepMovementsAsync(db, exercise, ct);
        await EquipmentConfigurationReferences.ValidateWorkoutOverridesForExerciseAsync(db, exercise, ct);
        await db.SaveChangesAsync(ct);

        return exercise;
    }

    internal static async Task LoadMissingStepMovementsAsync(PRLabPgDBContext db, Exercise exercise, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        var ids = exercise.Steps
            .Where(step => step.Movement is null)
            .Select(step => step.MovementId)
            .Distinct()
            .ToArray();
        if (ids.Length > 0)
        {
            await db.Movements
                .Where(movement => ids.Contains(movement.Id))
                .Include(movement => movement.ExecutionPositions)
                .Include(movement => movement.EquipmentRequirements)
                .LoadAsync(ct);
        }
    }

    public async Task<bool> ExistsAsync(
        ExerciseId id,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyId(
            id,
            nameof(id));

        return await BaseExerciseLookupQuery()
            .AnyAsync(
                exercise => exercise.Id == id,
                ct);
    }

    public async Task<bool> HasDependenciesAsync(ExerciseId id, CancellationToken ct)
    {
        DomainGuard.NotEmptyId(id, nameof(id));
        if (await db.WorkoutBlockSegmentSteps.AnyAsync(step => step.ExerciseId == id, ct) ||
            await db.Set<ExerciseSteps>().AnyAsync(step => step.ExerciseId != id &&
                step.LoadTarget.LoadReference != null && step.LoadTarget.LoadReference.ExerciseId == id, ct))
        {
            return true;
        }

        return await db.WorkoutBlockSegmentSteps.AnyAsync(step => step.Prescription != null &&
            ((step.Prescription.LoadTarget != null && step.Prescription.LoadTarget.LoadReference != null &&
                step.Prescription.LoadTarget.LoadReference.ExerciseId == id) ||
             (step.Prescription.Partition != null && step.Prescription.Partition.RepeatDetails.Any(repeat =>
                repeat.LoadTarget != null && repeat.LoadTarget.LoadReference != null && repeat.LoadTarget.LoadReference.ExerciseId == id))), ct);
    }

    public Task<bool> NameExistsAsync(
        string name,
        CancellationToken ct)
    {
        return NameExistsAsync(
            name,
            excludedExerciseId: null,
            ct);
    }

    public async Task<bool> NameExistsAsync(
        string name,
        ExerciseId? excludedExerciseId,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyName(
            name,
            nameof(name));

        if (excludedExerciseId.HasValue)
        {
            DomainGuard.NotEmptyId(
                excludedExerciseId.Value,
                nameof(excludedExerciseId));
        }

        var nameKey = FormatingUtilities.NormalizeNameKey(name);

        return await BaseExerciseLookupQuery()
            .AnyAsync(
                exercise =>
                    exercise.NameKey == nameKey &&
                    (!excludedExerciseId.HasValue ||
                     exercise.Id != excludedExerciseId.Value),
                ct);
    }

    private IQueryable<Exercise> BaseExerciseReadQuery()
    {
        return db.Exercises
            .ForFullRead()
            .WithAliases();
    }

    private IQueryable<Exercise> BaseExerciseWriteQuery()
    {
        return db.Exercises
            .ForFullWrite();
    }

    private IQueryable<Exercise> BaseExerciseLookupQuery()
    {
        return db.Exercises
            .ActiveOnly()
            .AsNoTracking();
    }
}
