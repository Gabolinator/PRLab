using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutInstructionSemantic(WorkoutSemanticOrigin Origin, WorkoutInstructionKind Instruction)
    : WorkoutImportSemanticItem(Origin);
