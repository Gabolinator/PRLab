using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
public static partial class MovementUpdateMapper
{
    public static MovementUpdate ToUpdate(
        Movement movement,
        MovementPutDTO payload,
        User? updatedBy = null)
    {
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(payload);

        var equipmentRequirements =
            payload.EquipmentRequirements
                .SelectMany(requirement =>
                    requirement.EquipmentIds
                        .Distinct()
                        .Select(equipmentId =>
                            MovementEquipmentRequirement.New(
                                movementId: movement.Id,
                                equipmentId: IdentifierMapper.ToEquipmentId(equipmentId),
                                groupKey: requirement.GroupKey,
                                kind: requirement.Kind)))
                .ToList();

        var muscles =
            payload.Muscles
                .DistinctBy(muscle => muscle.MuscleId)
                .Select(muscle =>
                    MovementMuscle.New(
                        movementId: movement.Id,
                        muscleId: IdentifierMapper.ToMuscleId(muscle.MuscleId),
                        role: muscle.Role))
                .ToList();

        var patterns =
            payload.Patterns
                .Distinct()
                .Select(pattern =>
                    MovementPatternTag.New(
                        movementId: movement.Id,
                        pattern: pattern))
                .ToList();

        return MapUpdate(payload, equipmentRequirements, muscles, patterns, updatedBy);
    }

    // The existing movement PUT leaves laterality and allowed load targets untouched.
    [MapperIgnoreSource(nameof(MovementPutDTO.Laterality))]
    // These collections have already been built by the domain factories above.
    [MapperIgnoreSource(nameof(MovementPutDTO.EquipmentRequirements))]
    [MapperIgnoreSource(nameof(MovementPutDTO.Muscles))]
    [MapperIgnoreSource(nameof(MovementPutDTO.Patterns))]
    [MapperIgnoreTarget(nameof(MovementUpdate.Laterality))]
    [MapperIgnoreTarget(nameof(MovementUpdate.AllowedLoadTargetTypes))]
    [MapProperty(nameof(MovementPutDTO.VariantOfMovementId), nameof(MovementUpdate.VariantOfId))]
    [MapValue(nameof(MovementUpdate.WasVariantOfProvided), true)]
    private static partial MovementUpdate MapUpdate(
        MovementPutDTO payload,
        IReadOnlyCollection<MovementEquipmentRequirement> equipmentRequirements,
        IReadOnlyCollection<MovementMuscle> muscles,
        IReadOnlyCollection<MovementPatternTag> patterns,
        User? updatedBy);

}