using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutWorkSemantic(
    WorkoutSemanticOrigin Origin, WorkTargetType TargetType, decimal Value, int? SetCount, WorkTargetScope Scope)
    : WorkoutImportSemanticItem(Origin);
