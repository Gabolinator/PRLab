using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementExecutionPositionGetDTO(
    Guid Id,
    string Name,
    MovementPositionType PositionType,
    bool SupportsPause,
    bool SupportsIsometricHold);
