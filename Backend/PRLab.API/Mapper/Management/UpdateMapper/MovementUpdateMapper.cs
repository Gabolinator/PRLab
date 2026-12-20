using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
public static partial class MovementUpdateMapper
{
    public static MovementUpdate ToUpdate(
        MovementId movementId,
        MovementPutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var equipmentRequirements =
            payload.EquipmentRequirements?.SelectMany(requirement =>
                    requirement.EquipmentIds
                        .Distinct()
                        .Select(equipmentId =>
                            MovementEquipmentRequirement.New(
                                movementId: movementId,
                                equipmentId: IdentifierMapper.ToEquipmentId(equipmentId),
                                groupKey: requirement.GroupKey,
                                kind: requirement.Kind)))
                .ToList();

        var muscles =
            payload.Muscles?.DistinctBy(muscle => muscle.MuscleId)
                .Select(muscle =>
                    MovementMuscle.New(
                        movementId: movementId,
                        muscleId: IdentifierMapper.ToMuscleId(muscle.MuscleId),
                        role: muscle.Role))
                .ToList();

        var patterns =
            payload.Patterns?.Distinct()
                .Select(pattern =>
                    MovementPatternTag.New(
                        movementId: movementId,
                        pattern: pattern))
                .ToList();

        return MapUpdate(payload, equipmentRequirements, muscles, patterns);
    }

    // These collections have already been built by the domain factories above.
    [MapperIgnoreSource(nameof(MovementPutDTO.EquipmentRequirements))]
    [MapperIgnoreSource(nameof(MovementPutDTO.Muscles))]
    [MapperIgnoreSource(nameof(MovementPutDTO.Patterns))]
    [MapperIgnoreTarget(nameof(MovementUpdate.UpdatedBy))]
    [MapProperty(nameof(MovementPutDTO.VariantOfMovementId), nameof(MovementUpdate.VariantOfId))]
    [MapValue(nameof(MovementUpdate.WasVariantOfProvided), true)]
    private static partial MovementUpdate MapUpdate(
        MovementPutDTO payload,
        IReadOnlyCollection<MovementEquipmentRequirement>? equipmentRequirements,
        IReadOnlyCollection<MovementMuscle>? muscles,
        IReadOnlyCollection<MovementPatternTag>? patterns);

}
