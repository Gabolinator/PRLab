using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutMeasurementSemantic(WorkoutSemanticOrigin Origin, MeasurementTarget Target)
    : WorkoutImportSemanticItem(Origin);
