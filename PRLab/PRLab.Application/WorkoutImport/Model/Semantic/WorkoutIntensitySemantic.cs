using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutIntensitySemantic(WorkoutSemanticOrigin Origin, IntensityLevel Intensity)
    : WorkoutImportSemanticItem(Origin);
