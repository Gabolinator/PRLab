namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutAddedLoadSemantic(WorkoutSemanticOrigin Origin, bool AddedLoad) : WorkoutImportSemanticItem(Origin);
