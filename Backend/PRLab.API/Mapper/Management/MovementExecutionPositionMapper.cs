using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.Domain.Model.Value;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class MovementExecutionPositionMapper
{
    public static partial MovementExecutionPositionGetDTO ToGetDTO(MovementExecutionPosition position);

    public static IReadOnlyList<MovementDefaultExecutionPositionGetDTO> ToDefaultPositionDTOs(Movement movement) =>
        movement.DefaultExecutionPositions
            .OrderBy(entry => entry.Intent)
            .Select(MapDefaultPosition)
            .ToArray();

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

    private static partial MovementDefaultExecutionPositionGetDTO MapDefaultPosition(
        MovementDefaultExecutionPosition position);
}
