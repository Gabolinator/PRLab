using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutPartitionSemantic(
    WorkoutSemanticOrigin Origin,
    WorkPartitionStrategy Strategy) : WorkoutImportSemanticItem(Origin);
