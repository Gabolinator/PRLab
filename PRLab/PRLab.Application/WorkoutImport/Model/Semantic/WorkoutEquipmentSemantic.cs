using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutEquipmentSemantic(
    WorkoutSemanticOrigin Origin, string Name, WorkoutEquipmentRelation? Relation = null,
    int? Quantity = null, decimal? HeightCentimeters = null) : WorkoutImportSemanticItem(Origin)
{
    public EquipmentId? EquipmentId { get; init; }

    public WorkTargetType? WorkTargetHint { get; init; }
}
