namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutCalorieRateSemantic(WorkoutSemanticOrigin Origin, decimal CaloriesPerHour)
    : WorkoutImportSemanticItem(Origin);
