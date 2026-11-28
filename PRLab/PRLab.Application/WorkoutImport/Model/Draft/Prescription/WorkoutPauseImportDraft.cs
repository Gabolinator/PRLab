using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutPauseImportDraft
{
    public int? DurationSeconds { get; init; }

    public WorkoutExecutionScope Scope { get; init; } = WorkoutExecutionScope.Exercise;

    public WorkoutPausePosition? Position { get; init; }

    public static WorkoutPauseImportDraft FromSemantic(WorkoutPauseSemantic pause) =>
        new() { Position = pause.Position };
}
