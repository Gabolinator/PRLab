using PRLab.API.DTO.Shared.MovementCategory;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Shared.Muscle;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.API.DTO.Shared.Movement;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.Mapper.Shared;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class MovementMapper
{
    public static MovementGetDTO ToGetDTO(Movement movement)
    {
        return ToGetDTO(
            movement,
            (LocalizationHelper.Language?)null);
    }

    public static MovementGetDTO ToGetDTO(
        Movement movement,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(movement);

        var aliases =
            movement.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray();

        var category = movement.MovementCategory is null
            ? null
            : MovementCategoryMapper.ToSummaryDTO(movement.MovementCategory);

        return MapResponse(
            movement,
            DescriptionMapper.ToGetDTO(movement.Description, language),
            category,
            aliases,
            MovementExecutionPositionMapper.ToDefaultPositionDTOs(movement));
    }

    public static IReadOnlyCollection<MovementGetDTO> ToGetDTOs(
        IReadOnlyCollection<Movement> movements)
    {
        return ToGetDTOs(
            movements,
            (LocalizationHelper.Language?)null);
    }

    public static IReadOnlyCollection<MovementGetDTO> ToGetDTOs(
        IReadOnlyCollection<Movement> movements,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(movements);

        return movements
            .Select(movement => ToGetDTO(movement, language))
            .ToList();
    }

    [UserMapping]
    public static MovementSummaryDTO ToSummaryDTO(Movement movement)
    {
        ArgumentNullException.ThrowIfNull(movement);

        return MapSummary(movement);
    }

    private static IReadOnlyList<MovementEquipmentRequirementGetDTO> ToEquipmentRequirementGetDTOs(
        IReadOnlyCollection<MovementEquipmentRequirement> requirements)
    {
        return requirements
            .GroupBy(requirement => new
            {
                requirement.GroupKey,
                requirement.Kind
            })
            .OrderBy(group => group.Key.Kind)
            .ThenBy(group => group.Key.GroupKey)
            .Select(group =>
                new MovementEquipmentRequirementGetDTO(
                    group.Key.GroupKey,
                    group.Key.Kind,
                    group
                        .Where(requirement => requirement.Equipment is not null)
                        .Select(requirement =>
                            EquipmentSummaryMapper.ToSummaryDTO(requirement.Equipment))
                        .OrderBy(equipment => equipment.Name)
                        .ToList()))
            .ToList();
    }

    [MapProperty(nameof(Movement.Visibility) + "." + nameof(VisibilityInfo.Scope), nameof(MovementGetDTO.Visibility))]
    [MapProperty(nameof(Movement.AllowedWorkTargets), nameof(MovementGetDTO.AllowedWorkTargetTypes), Use = nameof(MapAllowedWorkTargetTypes))]
    [MapProperty(nameof(Movement.EquipmentRequirements), nameof(MovementGetDTO.EquipmentRequirements), Use = nameof(ToEquipmentRequirementGetDTOs))]
    [MapPropertyFromSource(nameof(MovementGetDTO.PrimaryMuscles), Use = nameof(MapPrimaryMuscles))]
    [MapPropertyFromSource(nameof(MovementGetDTO.SecondaryMuscles), Use = nameof(MapSecondaryMuscles))]
    [MapPropertyFromSource(nameof(MovementGetDTO.StabilizerMuscles), Use = nameof(MapStabilizerMuscles))]
    [MapPropertyFromSource(nameof(MovementGetDTO.Variants), Use = nameof(MapVariants))]
    [MapPropertyFromSource(nameof(MovementGetDTO.Patterns), Use = nameof(MapPatterns))]
    [MapProperty(nameof(Movement.VariantOf), nameof(MovementGetDTO.VariantOfMovement))]
    [MapPropertyFromSource(nameof(MovementGetDTO.ExecutionPositions), Use = nameof(MapExecutionPositions))]
    private static partial MovementGetDTO MapResponse(
        Movement movement,
        DescriptionGetDTO description,
        MovementCategorySummaryDTO? category,
        IReadOnlyList<string> aliases,
        IReadOnlyList<MovementDefaultExecutionPositionGetDTO> defaultExecutionPositions);

    [UserMapping(Default = false)]
    private static partial MovementSummaryDTO MapSummary(Movement movement);

    private static IReadOnlyList<WorkTargetType> MapAllowedWorkTargetTypes(
        IReadOnlyCollection<MovementAllowedWorkTarget> targets) =>
        targets
            .Select(target => target.TargetType)
            .OrderBy(targetType => targetType)
            .ToList();

    private static IReadOnlyList<MuscleSummaryDTO> MapPrimaryMuscles(Movement movement) =>
        MapMuscles(movement, MuscleRole.Primary);

    private static IReadOnlyList<MuscleSummaryDTO> MapSecondaryMuscles(Movement movement) =>
        MapMuscles(movement, MuscleRole.Secondary);

    private static IReadOnlyList<MuscleSummaryDTO> MapStabilizerMuscles(Movement movement) =>
        MapMuscles(movement, MuscleRole.Stabilizer);

    private static IReadOnlyList<MovementSummaryDTO> MapVariants(Movement movement) =>
        movement.Variants.Where(variant => !variant.Audit.IsDeleted).Select(ToSummaryDTO).ToArray();

    private static IReadOnlyList<MuscleSummaryDTO> MapMuscles(Movement movement, MuscleRole role) =>
        movement.Muscles
            .Where(muscle => muscle.Role == role && muscle.Muscle is not null)
            .Select(muscle => MuscleMapper.ToSummaryDTO(muscle.Muscle))
            .ToList();

    private static IReadOnlyList<MovementPattern> MapPatterns(Movement movement) =>
        movement.Patterns
            .Select(pattern => pattern.Pattern)
            .OrderBy(pattern => pattern)
            .ToList();

    private static IReadOnlyList<MovementExecutionPositionGetDTO> MapExecutionPositions(Movement movement) =>
        movement.ExecutionPositions
            .OrderBy(position => position.NameKey, StringComparer.Ordinal)
            .Select(MovementExecutionPositionMapper.ToGetDTO)
            .ToArray();
}
