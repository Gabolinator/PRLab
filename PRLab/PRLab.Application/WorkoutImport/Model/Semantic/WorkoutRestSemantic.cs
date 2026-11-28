namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutRestSemantic(WorkoutSemanticOrigin Origin, int Seconds, bool IsMinimum)
    : WorkoutImportSemanticItem(Origin);
