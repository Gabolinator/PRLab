namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutHoldSemantic(WorkoutSemanticOrigin Origin, int SecondsPerRep, WorkoutSemanticOrigin WorkOrigin)
    : WorkoutImportSemanticItem(Origin)
{
    public string? NamedPosition { get; init; }
    public bool UseMovementDefault { get; init; }
}
