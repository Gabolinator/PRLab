using PRLab.Application.WorkoutImport.Model.Reference;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutImportExerciseInterpretation(
    WorkoutImportExerciseReference Exercise,
    WorkoutSemanticSource Source,
    IReadOnlyList<WorkoutImportSemanticItem> SemanticItems);
