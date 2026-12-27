using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutCircuitRepeatSemantic(WorkoutSemanticOrigin Origin, int Count, WorkIntent Intent)
    : WorkoutImportSemanticItem(Origin);
