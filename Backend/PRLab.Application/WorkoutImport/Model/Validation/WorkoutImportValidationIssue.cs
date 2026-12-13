using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Validation;

public sealed record WorkoutImportValidationIssue
{
    public required string Code { get; init; }

    public required WorkoutImportValidationSeverity Severity { get; init; }

    public required string Message { get; init; }

    public WorkoutImportValidationLocation? Location { get; init; }

    public string? SourceReference => Location?.SourceReference;

    public decimal? Confidence { get; init; }
}
