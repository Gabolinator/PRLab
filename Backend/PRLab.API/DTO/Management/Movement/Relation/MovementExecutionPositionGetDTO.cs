using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementExecutionPositionGetDTO(
    MovementExecutionPositionId Id,
    string Name,
    MovementPositionType PositionType,
    bool SupportsPause,
    bool SupportsIsometricHold);
