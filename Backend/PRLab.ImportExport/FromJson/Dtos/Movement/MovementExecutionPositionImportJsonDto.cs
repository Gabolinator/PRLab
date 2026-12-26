using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.ImportExport.FromJson.Dtos.Movement;

public sealed record MovementExecutionPositionImportJsonDto(
    Guid Id,
    string Name,
    MovementPositionType PositionType,
    bool SupportsPause,
    bool SupportsIsometricHold)
{
    public static MovementExecutionPositionImportJsonDto FromPosition(MovementExecutionPosition position) =>
        new(position.Id.Value, position.Name, position.PositionType, position.SupportsPause, position.SupportsIsometricHold);
}
