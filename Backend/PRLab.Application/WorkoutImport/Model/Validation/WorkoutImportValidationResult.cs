using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Validation;

public sealed record WorkoutImportValidationResult
{
    public IReadOnlyList<WorkoutImportValidationIssue> Issues { get; init; } = [];

    public bool IsValid => Issues.All(issue => issue.Severity != WorkoutImportValidationSeverity.Error);
}
