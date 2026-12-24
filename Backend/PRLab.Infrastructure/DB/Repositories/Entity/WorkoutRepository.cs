using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Models.DB.Querying;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.Infrastructure.DB.Repositories.Entity;

public class WorkoutRepository(PRLabPgDBContext db) : IWorkoutRepository
{
    public Task<Workout?> GetByIdAsync(WorkoutId id, CancellationToken ct)
    {
        DomainGuard.NotEmptyId(id, nameof(WorkoutId));
        
        return BaseWorkoutReadQuery()
            .FirstOrDefaultAsync(workout=> workout.Id == id, ct);
    }

    public async Task<Workout?> GetByNameAsync(string name, CancellationToken ct)
    {
        DomainGuard.NotEmptyName(name, nameof(Workout));

        var nameKey = FormatingUtilities.NormalizeNameKey(name);

        return await BaseWorkoutReadQuery()
            .FirstOrDefaultAsync(
                movement => movement.NameKey == nameKey,
                ct);
    }

    public async Task<Workout?> GetTrackedByNameAsync(string name, CancellationToken ct)
    {
        DomainGuard.NotEmptyName(name, nameof(Workout));

        var nameKey = FormatingUtilities.NormalizeNameKey(name);

        return await BaseWorkoutWriteQuery()
            .FirstOrDefaultAsync(
                movement => movement.NameKey == nameKey,
                ct);
    }

    public Task<Workout?> GetTrackedByIdAsync(WorkoutId id, CancellationToken ct)
    {
        DomainGuard.NotEmptyId(id, nameof(WorkoutId));
        
        return BaseWorkoutWriteQuery()
            .FirstOrDefaultAsync(workout=> workout.Id == id, ct);
    }

    public async Task<IReadOnlyCollection<Workout>> ListAsync(CancellationToken ct)
    {
       return await BaseWorkoutReadQuery()
           .OrderBy(workout => workout.Name)
           .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Workout>> ListAvailableToUserAsync(UserId userId, CancellationToken ct)
    {
        // get all public + owned by user - IsVisibleToUser just checks IsPublic visibility for now 
        var ownedByUser = await ListByAuthorIdAsync(userId, ct);
        var publicWorkouts =  await BaseWorkoutReadQuery()
            .Where(workout => workout.Visibility.Scope == VisibilityScope.Public)
            .OrderBy(workout => workout.Name)
            .ToListAsync(ct);
        
        return ownedByUser.Concat(publicWorkouts).DistinctBy(workout => workout.Id).ToList();
    }

    public async Task<IReadOnlyList<Workout>> ListByAuthorIdAsync(UserId userId, CancellationToken ct)
    {
       return await BaseWorkoutReadQuery()
            .Where(workout => workout.Ownership.OwnerUserId == userId)
            .OrderBy(workout => workout.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Workout>> ListImportedBySourceDateAsync(
        UserId ownerUserId, DateOnly sourceItemDate, CancellationToken ct = default)
    {
        DomainGuard.NotEmptyId(ownerUserId, nameof(ownerUserId));

        return await ImportedBySourceDateQuery(ownerUserId, sourceItemDate).ToListAsync(ct);
    }

    internal IQueryable<Workout> ImportedBySourceDateQuery(UserId ownerUserId, DateOnly sourceItemDate) =>
        BaseWorkoutReadQuery().Where(workout =>
            workout.Ownership.Origin == DataOrigin.Imported &&
            workout.Ownership.OwnerUserId == ownerUserId &&
            workout.Provenance!.SourceItemDate == sourceItemDate);

    public async Task<Workout> CreateAsync(Workout workout, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workout);
       
        await EquipmentConfigurationReferences.ValidateWorkoutAsync(db, workout, ct);
        var previouslyTracked = db.ChangeTracker.Entries()
            .Select(entry => entry.Entity)
            .ToHashSet(ReferenceEqualityComparer.Instance);

        try
        {
            await db.Workouts.AddAsync(workout, ct);
            await SaveOrderedAggregateAsync(ct);
        }
        catch
        {
            // A rolled-back insert remains pending in EF. Remove only this attempt's new entries.
            var newEntries = db.ChangeTracker.Entries()
                .Where(entry => !previouslyTracked.Contains(entry.Entity))
                .ToArray();
            foreach (var entry in newEntries)
            {
                entry.State = EntityState.Detached;
            }

            throw;
        }

        return workout;
    }

    public async Task<Workout> UpdateAsync(Workout workout, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workout);

        DomainGuard.ValidRequiredId(workout.Id, nameof(Workout));

        if (!workout.Audit.IsDeleted)
        {
            await EquipmentConfigurationReferences.ValidateWorkoutAsync(db, workout, ct);
        }

        await SaveOrderedAggregateAsync(ct);
        return workout;
    }

    private async Task SaveOrderedAggregateAsync(CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        var assignments = db.ChangeTracker.Entries<WorkoutBlockAssignment>().ToArray();
        var segments = db.ChangeTracker.Entries<WorkoutBlockSegment>().ToArray();
        var steps = db.ChangeTracker.Entries<WorkoutBlockSegmentStep>().ToArray();
        var blocks = db.ChangeTracker.Entries<WorkoutBlock>().ToArray();
        var existingBlocks = blocks.Where(entry => entry.State != EntityState.Added).Select(entry => entry.Entity.Id).ToHashSet();
        var changedSteps = steps.Where(entry => entry.State is EntityState.Added or EntityState.Deleted or EntityState.Modified)
            .Select(entry => entry.Entity.SegmentId).ToHashSet();
        var changedBlocks = blocks.Where(entry => entry.State == EntityState.Modified ||
                entry.Reference(block => block.Audit).TargetEntry?.State is EntityState.Added or EntityState.Modified)
            .Select(entry => entry.Entity.Id)
            .Concat(segments.Where(entry => entry.State is EntityState.Added or EntityState.Deleted or EntityState.Modified ||
                changedSteps.Contains(entry.Entity.Id)).Select(entry => entry.Entity.WorkoutBlockId))
            .Where(existingBlocks.Contains).Distinct().ToArray();
        var referencedBlocks = assignments.Where(entry => entry.State != EntityState.Unchanged)
            .Select(entry => entry.Entity.WorkoutBlockId).Concat(changedBlocks)
            .Where(existingBlocks.Contains).Distinct().OrderBy(id => id.Value).ToArray();

        var workoutIds = assignments.Where(ChangesSequence).Select(entry => entry.Entity.WorkoutId).Distinct().ToArray();
        var blockIds = segments.Where(ChangesSequence).Select(entry => entry.Entity.WorkoutBlockId).Distinct().ToArray();
        var segmentIds = steps.Where(ChangesSequence).Select(entry => entry.Entity.SegmentId).Distinct().ToArray();
        if (workoutIds.Length == 0 && blockIds.Length == 0 && segmentIds.Length == 0 && referencedBlocks.Length == 0)
        {
            await db.SaveChangesAsync(ct);
            return;
        }

        var originalSequences = assignments.Where(entry => workoutIds.Contains(entry.Entity.WorkoutId)).Cast<EntityEntry>()
            .Concat(segments.Where(entry => blockIds.Contains(entry.Entity.WorkoutBlockId)))
            .Concat(steps.Where(entry => segmentIds.Contains(entry.Entity.SegmentId)))
            .Where(entry => entry.State != EntityState.Added)
            .Select(entry => (Entry: entry, Sequence: (int)entry.Property("Sequence").OriginalValue!)).ToArray();

        // Move existing positive sequences out of the final range before EF writes inserts, deletes and swaps.
        // The unique indexes remain enforced, and the intermediate values are never committed.
        var existingTransaction = db.Database.CurrentTransaction;
        await using var transaction = existingTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var activeTransaction = existingTransaction ?? transaction!;
        const string savepoint = "WorkoutSequenceUpdate";
        if (existingTransaction is not null)
        {
            await activeTransaction.CreateSavepointAsync(savepoint, ct);
        }

        try
        {
            var existingWorkouts = db.ChangeTracker.Entries<Workout>()
                .Where(entry => entry.State != EntityState.Added)
                .Select(entry => entry.Entity.Id).ToHashSet();
            foreach (var id in workoutIds.Where(existingWorkouts.Contains).OrderBy(id => id.Value))
            {
                EnsureStaged(await db.Workouts.Where(workout => workout.Id == id && !workout.Audit.IsDeleted)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(workout => workout.Name, workout => workout.Name), ct), 1);
            }

            // Attaching and editing an existing block serialize on the same row. An edit prepared before
            // a concurrent attachment must be retried so the application can clone the newly shared block.
            foreach (var id in referencedBlocks)
            {
                EnsureStaged(await db.WorkoutBlocks.Where(block => block.Id == id && !block.Audit.IsDeleted)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(block => block.Name, block => block.Name), ct), 1);
            }
            foreach (var id in changedBlocks)
            {
                if (await db.WorkoutBlockAssignments.CountAsync(assignment => assignment.WorkoutBlockId == id, ct) > 1)
                {
                    throw new InvalidOperationException("The edited workout block is now shared. Reload the workout and try again.");
                }
            }

            foreach (var id in workoutIds)
            {
                var tracked = assignments.Where(entry => entry.Entity.WorkoutId == id && entry.State != EntityState.Added).Select(entry => entry.Entity.Id).ToArray();
                var group = db.WorkoutBlockAssignments.Where(item => item.WorkoutId == id);
                EnsureStaged(await group.CountAsync(ct), tracked.Length);
                if (tracked.Length == 0) continue;
                var count = await group.Where(item => tracked.Contains(item.Id))
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Sequence, item => -item.Sequence), ct);
                EnsureStaged(count, tracked.Length);
                RestoreSequence(assignments.Where(entry => entry.Entity.WorkoutId == id));
            }

            foreach (var id in blockIds)
            {
                var tracked = segments.Where(entry => entry.Entity.WorkoutBlockId == id && entry.State != EntityState.Added).Select(entry => entry.Entity.Id).ToArray();
                var group = db.WorkoutBlockSegments.Where(item => item.WorkoutBlockId == id);
                EnsureStaged(await group.CountAsync(ct), tracked.Length);
                if (tracked.Length == 0) continue;
                var count = await group.Where(item => tracked.Contains(item.Id))
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Sequence, item => -item.Sequence), ct);
                EnsureStaged(count, tracked.Length);
                RestoreSequence(segments.Where(entry => entry.Entity.WorkoutBlockId == id));
            }

            foreach (var id in segmentIds)
            {
                var tracked = steps.Where(entry => entry.Entity.SegmentId == id && entry.State != EntityState.Added).Select(entry => entry.Entity.Id).ToArray();
                var group = db.WorkoutBlockSegmentSteps.Where(item => item.SegmentId == id);
                EnsureStaged(await group.CountAsync(ct), tracked.Length);
                if (tracked.Length == 0) continue;
                var count = await group.Where(item => tracked.Contains(item.Id))
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Sequence, item => -item.Sequence), ct);
                EnsureStaged(count, tracked.Length);
                RestoreSequence(steps.Where(entry => entry.Entity.SegmentId == id));
            }

            await db.SaveChangesAsync(ct);
            if (transaction is not null)
                await transaction.CommitAsync(ct);
            else
                await activeTransaction.ReleaseSavepointAsync(savepoint, ct);
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync(CancellationToken.None);
            else
                await activeTransaction.RollbackToSavepointAsync(savepoint, CancellationToken.None);
            foreach (var (entry, sequence) in originalSequences)
            {
                entry.Property("Sequence").OriginalValue = sequence;
            }
            throw;
        }
    }

    private static void EnsureStaged(int actual, int expected)
    {
        if (actual != expected)
        {
            throw new InvalidOperationException("Workout ordering changed concurrently. Reload the workout and try again.");
        }
    }

    private static bool ChangesSequence(EntityEntry entry) =>
        entry.State is EntityState.Added or EntityState.Deleted || entry.Property("Sequence").IsModified;

    private static void RestoreSequence<TEntity>(IEnumerable<EntityEntry<TEntity>> entries) where TEntity : class
    {
        foreach (var entry in entries.Where(entry => entry.State != EntityState.Added))
        {
            var sequence = entry.Property("Sequence");
            sequence.OriginalValue = -(int)sequence.OriginalValue!;
            if (entry.State is EntityState.Unchanged or EntityState.Modified)
            {
                sequence.IsModified = true;
            }
        }
    }

    public Task<bool> ExistsAsync(WorkoutId id, CancellationToken ct)
    {
        DomainGuard.NotEmptyId(id, nameof(WorkoutId));
        
        return BaseWorkoutReadQuery()
            .AnyAsync(workout => workout.Id == id, ct);
    }

    public Task<bool> NameExistsAsync(string name, WorkoutId? excludedWorkoutId, CancellationToken ct)
    {
        DomainGuard.NotEmptyName(name, nameof(Workout));
        
        var nameKey = FormatingUtilities.NormalizeNameKey(name);
        
        return BaseWorkoutReadQuery()
            .AnyAsync(
                workout =>
                    workout.NameKey == nameKey &&
                    !workout.Audit.IsDeleted &&
                    (!excludedWorkoutId.HasValue || workout.Id != excludedWorkoutId.Value),
                ct);
    }

    public Task<IReadOnlyList<Workout>> SearchAsync(WorkoutSearchQuery query, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
    
    private IQueryable<Workout> BaseWorkoutReadQuery()
    {
        return db.Workouts.ForFullRead();
    }

    private IQueryable<Workout> BaseWorkoutWriteQuery()
    {
        return db.Workouts.ForFullWrite();
    }
}
