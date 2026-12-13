using PRLab.API.DTO.Shared.Equipment;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementEquipmentRequirementGetDTO(
    string GroupKey,
    EquipmentRequirementKind Kind,
    IReadOnlyList<EquipmentSummaryDTO> Options);