using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Movement.Relation;

public sealed record MovementDefaultPausePositionPutDTO
{
    public required MovementExecutionPositionId PositionId { get; init; }
}
