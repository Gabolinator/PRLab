using PRLab.Domain.Model.Value.Enum.Prescription.Rest;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutRestSemantic(
    WorkoutSemanticOrigin Origin,
    RestPolicy Policy,
    int? Seconds = null,
    int? MinimumSeconds = null,
    int? MaximumSeconds = null)
    : WorkoutImportSemanticItem(Origin);