using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public class WorkoutImportWarning
{
    public required WorkoutImportIssueSeverity Severity { get; init; }
    
    public required string Message { get; init; }
}
