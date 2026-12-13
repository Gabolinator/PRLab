using PRLab.Domain.Model.Entity;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Materialization;

public sealed record WorkoutImportMaterializationResult
{
    public WorkoutImportMaterializationStatus Status { get; }

    public Workout? MaterializedWorkout { get; }

    public IReadOnlyList<WorkoutImportMaterializationIssue> Issues { get; }

    public bool IsSuccess =>
        Status is WorkoutImportMaterializationStatus.Success
            or WorkoutImportMaterializationStatus.SuccessWithWarnings;

    public bool HasWarnings =>
        Issues.Any(issue =>
            issue.Severity == WorkoutImportMaterializationSeverity.Warning);

    public bool HasErrors =>
        Issues.Any(issue =>
            issue.Severity == WorkoutImportMaterializationSeverity.Error);

    private WorkoutImportMaterializationResult(
        WorkoutImportMaterializationStatus status,
        Workout? materializedWorkout,
        IReadOnlyList<WorkoutImportMaterializationIssue> issues)
    {
        Status = status;
        MaterializedWorkout = materializedWorkout;
        Issues = Array.AsReadOnly(issues.ToArray());
    }

    public static WorkoutImportMaterializationResult Success(
        Workout workout,
        IReadOnlyList<WorkoutImportMaterializationIssue>? issues = null)
    {
        ArgumentNullException.ThrowIfNull(workout);

        issues ??= [];

        if (issues.Any(issue =>
                issue.Severity != WorkoutImportMaterializationSeverity.Warning))
        {
            throw new ArgumentException(
                "A successful materialization cannot contain non-warning issues.",
                nameof(issues));
        }

        var status = issues.Count > 0
            ? WorkoutImportMaterializationStatus.SuccessWithWarnings
            : WorkoutImportMaterializationStatus.Success;

        return new WorkoutImportMaterializationResult(
            status,
            workout,
            issues);
    }

    public static WorkoutImportMaterializationResult Failed(
        IReadOnlyList<WorkoutImportMaterializationIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);

        if (issues.All(issue => issue.Severity != WorkoutImportMaterializationSeverity.Error))
        {
            throw new ArgumentException(
                "A failed materialization must contain at least one error.",
                nameof(issues));
        }

        return new WorkoutImportMaterializationResult(
            WorkoutImportMaterializationStatus.Failed,
            null,
            issues);
    }
}