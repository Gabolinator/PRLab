using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementEquipmentRequirementPutDTO
{
    public required string GroupKey { get; init; }

    public required EquipmentRequirementKind Kind { get; init; }

    public required IReadOnlyList<Guid> EquipmentIds { get; init; }
}