namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutTechniqueSemantic(WorkoutSemanticOrigin Origin, string Technique)
    : WorkoutImportSemanticItem(Origin);
