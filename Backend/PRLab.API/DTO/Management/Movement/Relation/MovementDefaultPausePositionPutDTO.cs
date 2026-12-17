
namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementDefaultPausePositionPutDTO
{
    public required Guid PositionId { get; init; }
}
