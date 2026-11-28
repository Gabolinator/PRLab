namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutEquipmentQuantitySemantic(WorkoutSemanticOrigin Origin, int Quantity)
    : WorkoutImportSemanticItem(Origin);
