using PRLab.Domain.Model.Value.Enum.Prescription.Load;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutLoadSemantic(WorkoutSemanticOrigin Origin, decimal Value, LoadUnit Unit)
    : WorkoutImportSemanticItem(Origin);
