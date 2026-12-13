using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutExerciseSemanticTarget(ExerciseId ExerciseId, string? SourceReference, int SourceOffset)
    : WorkoutSemanticTarget;
