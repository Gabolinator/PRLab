using PRLab.API.DTO.Management.Movement;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.Mapper.Shared;
using PRLab.Application.Features.Movement;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class MovementCommandMapper
{
    [MapProperty(nameof(MovementPostDTO.Descriptor), nameof(CreateMovementCommand.DescriptionContent), Use = nameof(DescriptionContent))]
    public static partial CreateMovementCommand ToCreateCommand(MovementPostDTO payload);

    public static partial MovementPositionInput ToPositionInput(MovementExecutionPositionWriteDTO payload);

    private static string? DescriptionContent(DescriptionPostDTO? description) => description?.Content;
}
