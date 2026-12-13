using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementEquipmentRequirementPostDTO
{
    public required string GroupKey { get; init; }

    public required EquipmentRequirementKind Kind { get; init; }

    public required IReadOnlyList<EquipmentId> EquipmentIds { get; init; }
}