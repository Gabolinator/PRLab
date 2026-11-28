using PRLab.Domain.Model.Value.Enum.Workout;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutBlockTypeSemantic(WorkoutSemanticOrigin Origin, WorkoutBlockType Type)
    : WorkoutImportSemanticItem(Origin);
