using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.Persistence;

public enum WorkoutImportPersistenceStatus
{
    NotRequested,
    Persisted,
    SkippedDuplicate,
    Failed
}

public sealed record WorkoutImportPersistenceResult
{
    public WorkoutImportPersistenceStatus Status { get; }

    public WorkoutId? WorkoutId { get; }

    public string? Error { get; }

    private WorkoutImportPersistenceResult(WorkoutImportPersistenceStatus status, WorkoutId? workoutId = null, string? error = null)
    {
        if (workoutId is { Value: var id } && id == Guid.Empty)
        {
            throw new ArgumentException("A persisted workout ID must be non-empty.", nameof(workoutId));
        }

        Status = status;
        WorkoutId = workoutId;
        Error = error;
    }

    public static WorkoutImportPersistenceResult NotRequested() => new(WorkoutImportPersistenceStatus.NotRequested);

    public static WorkoutImportPersistenceResult Persisted(WorkoutId workoutId) =>
        new(WorkoutImportPersistenceStatus.Persisted, workoutId);

    public static WorkoutImportPersistenceResult SkippedDuplicate(WorkoutId workoutId) =>
        new(WorkoutImportPersistenceStatus.SkippedDuplicate, workoutId);

    public static WorkoutImportPersistenceResult Failed(string error) =>
        new(WorkoutImportPersistenceStatus.Failed, error: error);
}
