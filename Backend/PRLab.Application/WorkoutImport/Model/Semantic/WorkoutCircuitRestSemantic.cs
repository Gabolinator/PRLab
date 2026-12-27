namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutCircuitRestSemantic(WorkoutSemanticOrigin Origin, int Seconds)
    : WorkoutImportSemanticItem(Origin);
