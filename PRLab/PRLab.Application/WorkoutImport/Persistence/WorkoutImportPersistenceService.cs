using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.WorkoutImport.DuplicateDetection;
using PRLab.Domain.Model.Entity;

namespace PRLab.Application.WorkoutImport.Persistence;

public sealed class WorkoutImportPersistenceService(
    IWorkoutImportDuplicateDetector duplicateDetector,
    IWorkoutRepository repository)
{
    public async Task<WorkoutImportPersistenceResult> PersistAsync(Workout workout, bool requested, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(workout);
        ct.ThrowIfCancellationRequested();
        if (!requested)
        {
            return WorkoutImportPersistenceResult.NotRequested();
        }

        try
        {
            var duplicate = await duplicateDetector.FindDuplicateAsync(workout, ct);
            if (duplicate is { } existingId)
            {
                return WorkoutImportPersistenceResult.SkippedDuplicate(existingId);
            }

            var saved = await repository.CreateAsync(workout, ct);
            return WorkoutImportPersistenceResult.Persisted(saved.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException && !ct.IsCancellationRequested)
        {
            return WorkoutImportPersistenceResult.Failed(exception.GetBaseException().Message);
        }
    }
}
