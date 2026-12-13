using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementExecutionPositionWriteDTO
{
    public required string Name { get; init; }

    public required MovementPositionType PositionType { get; init; }

    public required bool SupportsPause { get; init; }

    public required bool SupportsIsometricHold { get; init; }
}
