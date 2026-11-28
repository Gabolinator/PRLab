using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed class WorkoutImportAttributeAssignment
{
    public WorkoutImportAttributeType Type { get; init; } = WorkoutImportAttributeType.None;

    public required string Value { get; init; }
}
