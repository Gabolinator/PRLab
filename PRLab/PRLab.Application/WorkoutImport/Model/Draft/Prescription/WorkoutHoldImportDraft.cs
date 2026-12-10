using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutHoldImportDraft
{
    public required int DurationSeconds { get; init; }

    public required WorkoutExecutionScope Scope { get; init; }

    public WorkoutPausePosition? Position { get; init; }

    public WorkoutSemanticOrigin? Origin { get; init; }

    public static WorkoutHoldImportDraft FromSemantic(WorkoutHoldSemantic hold) =>
        new() { DurationSeconds = hold.SecondsPerRep, Scope = WorkoutExecutionScope.Rep, Origin = hold.Origin };
}
