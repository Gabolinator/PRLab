using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Movement;

public sealed record MovementExecutionPositionSeedJsonDto(
    Guid Id,
    string Name,
    MovementPositionType PositionType,
    bool SupportsPause,
    bool SupportsIsometricHold)
{
    public static MovementExecutionPositionSeedJsonDto FromPosition(MovementExecutionPosition position) =>
        new(position.Id.Value, position.Name, position.PositionType, position.SupportsPause, position.SupportsIsometricHold);
}
