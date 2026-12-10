using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.Infrastructure.DB.Helpers;

internal static class MovementExecutionReferenceGuard
{
    public static async Task ValidateChangesAsync(PRLabPgDBContext db, Movement movement, CancellationToken ct)
    {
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
        var references = await db.Set<ExerciseSteps>().AsNoTracking()
            .SelectMany(step => step.ExecutionDetails.PositionExecutions)
            .Where(execution => ids.Contains(execution.PositionId))
            .Select(execution => new { execution.PositionId, execution.Intent })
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
                    $"Position '{entry.Entity.Name}' on movement '{movement.Name}' is referenced by an exercise prescribing {reference.Intent}.");
            }
        }
    }
}
