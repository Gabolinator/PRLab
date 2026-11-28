using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutIntensitySemantic(WorkoutSemanticOrigin Origin, WorkoutTrainingIntensity Intensity)
    : WorkoutImportSemanticItem(Origin);
