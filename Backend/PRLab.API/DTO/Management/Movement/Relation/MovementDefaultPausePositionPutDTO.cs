using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementDefaultPausePositionPutDTO
{
    public required MovementExecutionPositionId PositionId { get; init; }
}
