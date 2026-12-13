using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutAssistanceSemantic(
    WorkoutSemanticOrigin Origin,
    AssistanceMechanism Mechanism,
    AssistanceEffect Effect) : WorkoutImportSemanticItem(Origin)
{
    public WorkoutEquipmentSemantic? SupportEquipment { get; init; }
    public WorkoutSemanticSource? ContactSource { get; init; }
    public string? AssociationIssue { get; init; }
}
