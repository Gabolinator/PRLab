namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutMovementQualitySemantic(WorkoutSemanticOrigin Origin, string Quality)
    : WorkoutImportSemanticItem(Origin);
