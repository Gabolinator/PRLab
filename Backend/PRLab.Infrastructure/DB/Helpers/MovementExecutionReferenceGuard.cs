using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.Infrastructure.DB.Helpers;

internal static class MovementExecutionReferenceGuard
{
    public static async Task ValidateChangesAsync(PRLabPgDBContext db, Movement movement, CancellationToken ct)
    {
        await ValidateLateralityAsync(db, movement, ct);
        var changedPositions = db.ChangeTracker.Entries<MovementExecutionPosition>()
            .Where(entry => entry.Entity.MovementId == movement.Id &&
                (entry.State == EntityState.Deleted || entry.State == EntityState.Modified &&
                    (!entry.Entity.SupportsPause || !entry.Entity.SupportsIsometricHold)))
            .ToDictionary(entry => entry.Entity.Id);
        if (changedPositions.Count == 0)
        {
            return;
        }

        var ids = changedPositions.Keys.ToArray();
        var intrinsic = db.Set<ExerciseSteps>().AsNoTracking()
            .SelectMany(step => step.ExecutionDetails.PositionExecutions)
            .Where(execution => ids.Contains(execution.PositionId))
            .Select(execution => new { execution.PositionId, execution.Intent });
        var overrides = db.Set<WorkoutBlockSegmentStep>().AsNoTracking()
            .SelectMany(step => EF.Property<List<RepExecutionOverride>>(step, "executionOverrides"))
            .SelectMany(item => item.ExecutionDetails.PositionExecutions)
            .Where(execution => ids.Contains(execution.PositionId))
            .Select(execution => new { execution.PositionId, execution.Intent });
        var references = await intrinsic.Concat(overrides)
            .Distinct()
            .ToArrayAsync(ct);
        foreach (var reference in references)
        {
            var entry = changedPositions[reference.PositionId];
            var supported = reference.Intent == RepPositionExecutionIntent.Pause
                ? entry.Entity.SupportsPause
                : entry.Entity.SupportsIsometricHold;
            if (entry.State == EntityState.Deleted || !supported)
            {
                throw new InvalidOperationException(
                    $"Position '{entry.Entity.Name}' on movement '{movement.Name}' is referenced by an exercise or workout prescribing {reference.Intent}.");
            }
        }
    }

    private static async Task ValidateLateralityAsync(PRLabPgDBContext db, Movement movement, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        if (movement.Laterality != MovementLaterality.Bilateral ||
            !db.Entry(movement).Property(item => item.Laterality).IsModified)
        {
            return;
        }

        if (await db.Set<ExerciseSteps>().AnyAsync(step => step.MovementId == movement.Id &&
            step.SideExecution != null && step.SideExecution != LateralityExecution.NotApplicable, ct))
        {
            throw new InvalidOperationException(
                $"Movement '{movement.Name}' is referenced by an exercise prescribing side-specific execution.");
        }
    }
}
