using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Materialization;

public sealed record WorkoutImportMaterializationIssue(
    WorkoutImportMaterializationIssueCode Code,
    WorkoutImportMaterializationSeverity Severity,
    string Message,
    string? Path = null);