using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutWorkWindowSemantic(WorkoutSemanticOrigin Origin, WorkMode Mode, int DurationSeconds)
    : WorkoutImportSemanticItem(Origin);
