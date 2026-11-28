namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutEquipmentHeightSemantic(WorkoutSemanticOrigin Origin, decimal Height)
    : WorkoutImportSemanticItem(Origin);
