using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportAttributeRule
{
    public required WorkoutImportAttributeMatchMode MatchMode { get; init; }

    public required IReadOnlyList<WorkoutImportAttributeAssignment> Assignments { get; init; }
}
