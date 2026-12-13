namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutEquipmentUnitSemantic(WorkoutSemanticOrigin Origin, string Unit) : WorkoutImportSemanticItem(Origin);
