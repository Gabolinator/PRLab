namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutHoldSemantic(WorkoutSemanticOrigin Origin, int SecondsPerRep, WorkoutSemanticOrigin WorkOrigin)
    : WorkoutImportSemanticItem(Origin);
