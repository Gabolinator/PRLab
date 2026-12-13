using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Enum.Equipment;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutEquipmentConfigurationDraft(
    EquipmentId? EquipmentId,
    string Name,
    WorkoutSemanticOrigin Origin,
    int? Quantity = null,
    decimal? Height = null,
    EquipmentMeasurementUnit? HeightUnit = null,
    WorkoutEquipmentRelation? Relation = null,
    string? AssociationIssue = null);
