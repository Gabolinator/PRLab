namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutSetCadenceSemantic(WorkoutSemanticOrigin Origin, int Seconds, WorkoutSemanticOrigin WorkOrigin)
    : WorkoutImportSemanticItem(Origin);
