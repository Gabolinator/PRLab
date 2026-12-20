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

    public static partial MovementDefaultExecutionPositionGetDTO MapDefaultPosition(
        MovementDefaultExecutionPosition position);
}
