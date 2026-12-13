namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutDistanceUnitSemantic(WorkoutSemanticOrigin Origin, string Unit) : WorkoutImportSemanticItem(Origin);
