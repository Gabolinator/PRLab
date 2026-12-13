using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutPauseSemantic(WorkoutSemanticOrigin Origin, WorkoutPausePosition? Position)
    : WorkoutImportSemanticItem(Origin);
