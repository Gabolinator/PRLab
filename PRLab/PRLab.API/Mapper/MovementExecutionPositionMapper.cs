using PRLab.API.DTO.Movement.Relation;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.Mapper;

public static class MovementExecutionPositionMapper
{
    public static MovementExecutionPositionGetDTO ToGetDTO(MovementExecutionPosition position) =>
        new(position.Id, position.Name, position.PositionType, position.SupportsPause, position.SupportsIsometricHold);

    public static MovementExecutionPosition Add(
        Movement movement,
        MovementExecutionPositionWriteDTO payload,
        User user) =>
        movement.AddExecutionPosition(
            payload.Name,
            payload.PositionType,
            payload.SupportsPause,
            payload.SupportsIsometricHold,
            user);

    public static void Update(
        Movement movement,
        MovementExecutionPositionId id,
        MovementExecutionPositionWriteDTO payload,
        User user) =>
        movement.UpdateExecutionPosition(
            id,
            payload.Name,
            payload.PositionType,
            payload.SupportsPause,
            payload.SupportsIsometricHold,
            user);
}
