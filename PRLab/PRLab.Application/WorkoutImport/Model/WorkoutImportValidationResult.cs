namespace PRLab.Application.WorkoutImport.Model;

public sealed record WorkoutImportValidationResult
{
    public IReadOnlyList<WorkoutImportValidationIssue> Issues { get; init; } = [];

    public bool IsValid => Issues.All(issue => issue.Severity != WorkoutImportValidationSeverity.Error);
}

public enum WorkoutImportValidationSeverity
{
    Info = 1,
    Warning = 2,
    Error = 3
}

public sealed record WorkoutImportValidationIssue
{
    public required string Code { get; init; }

    public required WorkoutImportValidationSeverity Severity { get; init; }

    public required string Message { get; init; }

    public string? SourceReference { get; init; }

    public decimal? Confidence { get; init; }
}
