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

public static class MovementMapper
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

        return new MovementGetDTO(
            movement.Id,
            movement.Name,
            DescriptionMapper.ToGetDTO(movement.Description, language),
            movement.MovementCategory is null
                ? null
                : MovementCategoryMapper.ToSummaryDTO(movement.MovementCategory),
            movement.DefaultWorkTargetType,
            movement.AllowedWorkTargets
                .Select(allowedWorkTarget => allowedWorkTarget.TargetType)
                .OrderBy(targetType => targetType)
                .ToList(),
            ToEquipmentRequirementGetDTOs(movement.EquipmentRequirements),
            movement.Muscles
                .Where(movementMuscle =>
                    movementMuscle.Role == MuscleRole.Primary
                    && movementMuscle.Muscle is not null)
                .Select(movementMuscle =>
                    MuscleMapper.ToSummaryDTO(movementMuscle.Muscle))
                .ToList(),
            movement.Muscles
                .Where(movementMuscle =>
                    movementMuscle.Role == MuscleRole.Secondary
                    && movementMuscle.Muscle is not null)
                .Select(movementMuscle =>
                    MuscleMapper.ToSummaryDTO(movementMuscle.Muscle))
                .ToList(),
            movement.PrimaryPattern,
            movement.Patterns
                .Select(pattern => pattern.Pattern)
                .OrderBy(pattern => pattern)
                .ToList(),
            movement.Laterality,
            movement.VariantOf is null
                ? null
                : ToSummaryDTO(movement.VariantOf),
            movement.Visibility.Scope)
        {
            Aliases = aliases,
            Technique = movement.Technique,
            ExecutionPositions = movement.ExecutionPositions
                .OrderBy(position => position.NameKey, StringComparer.Ordinal)
                .Select(MovementExecutionPositionMapper.ToGetDTO)
                .ToArray(),
            DefaultPausePositionId = movement.DefaultPausePositionId,
            DefaultExecutionPositions = MovementExecutionPositionMapper.ToDefaultPositionDTOs(movement),
            SupportsPause = movement.SupportsPause,
            SupportsIsometricHold = movement.SupportsIsometricHold
        };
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

    public static MovementSummaryDTO ToSummaryDTO(Movement movement)
    {
        ArgumentNullException.ThrowIfNull(movement);

        return new MovementSummaryDTO(
            movement.Id,
            movement.Name,
            movement.Technique);
    }

    public static Movement ToEntity(
        MovementPostDTO payload,
        User currentUser)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(currentUser);

        var movement = Movement.NewUserCreated(
            name: payload.Name,
            movementCategoryId: payload.MovementCategoryId,
            description: payload.Descriptor?.Content,
            owner: currentUser,
            defaultWorkTargetType: payload.DefaultWorkTargetType,
            laterality: payload.Laterality,
            technique: payload.Technique,
            allowedWorkTargetTypes: payload.AllowedWorkTargetTypes,
            visibilityScope: payload.Visibility);

        ApplyEquipmentRequirements(
            movement,
            payload.EquipmentRequirements,
            currentUser);

        ApplyMuscles(
            movement,
            payload.Muscles,
            currentUser);

        ApplyPatterns(
            movement,
            payload.Patterns,
            payload.PrimaryPattern,
            currentUser);

        if (payload.VariantOfMovementId.HasValue)
        {
            movement.MakeVariantOf(
                payload.VariantOfMovementId.Value,
                currentUser);
        }

        ApplyExecutionPositions(movement, payload, currentUser);
        return movement;
    }

    private static void ApplyExecutionPositions(Movement movement, MovementPostDTO payload, User user)
    {
        foreach (var position in payload.ExecutionPositions)
        {
            MovementExecutionPositionMapper.Add(movement, position, user);
        }

        var defaults = payload.DefaultExecutionPositions.ToList();
        if (payload.DefaultPausePositionName is { } legacyName)
        {
            defaults.Add(new MovementDefaultExecutionPositionPostDTO(RepPositionExecutionIntent.Pause, legacyName));
        }

        var positionsByIntent = new Dictionary<RepPositionExecutionIntent, MovementExecutionPositionId>();
        foreach (var entry in defaults)
        {
            ArgumentNullException.ThrowIfNull(entry);
            DomainGuard.NotEmptyName(entry.PositionName, nameof(entry.PositionName));
            var key = FormatingUtilities.NormalizeNameKey(entry.PositionName);
            var position = movement.ExecutionPositions.SingleOrDefault(position => position.NameKey == key) ??
                throw new ArgumentException($"The default {entry.Intent} position must name a position included in the request.");
            if (positionsByIntent.TryGetValue(entry.Intent, out var existing) && existing != position.Id)
            {
                throw new ArgumentException($"Conflicting defaults for {entry.Intent}.");
            }

            positionsByIntent[entry.Intent] = position.Id;
            movement.SetDefaultExecutionPosition(entry.Intent, position.Id, user);
        }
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

    private static void ApplyEquipmentRequirements(
        Movement movement,
        IReadOnlyCollection<MovementEquipmentRequirementPostDTO>? requirements,
        User? currentUser)
    {
        if (requirements is null)
        {
            return;
        }

        foreach (var requirement in requirements)
        {
            foreach (var equipmentId in requirement.EquipmentIds.Distinct())
            {
                if (requirement.Kind == EquipmentRequirementKind.Optional)
                {
                    movement.AddOptionalEquipment(
                        equipmentId,
                        requirement.GroupKey,
                        currentUser);
                }
                else
                {
                    movement.AddRequiredEquipmentOption(
                        equipmentId,
                        requirement.GroupKey,
                        currentUser);
                }
            }
        }
    }

    private static void ApplyMuscles(
        Movement movement,
        IReadOnlyCollection<MovementMusclePostDTO>? muscles,
        User? currentUser)
    {
        if (muscles is null)
        {
            return;
        }

        foreach (var muscle in muscles.DistinctBy(muscle => muscle.MuscleId))
        {
            movement.AddMuscle(
                muscle.MuscleId,
                muscle.Role,
                currentUser);
        }
    }

    private static void ApplyPatterns(
        Movement movement,
        IReadOnlyCollection<MovementPattern>? patterns,
        MovementPattern? primaryPattern,
        User? currentUser)
    {
        if (patterns is not null)
        {
            foreach (var pattern in patterns.Distinct())
            {
                movement.AddPattern(
                    pattern,
                    currentUser);
            }
        }

        if (primaryPattern.HasValue)
        {
            movement.SetPrimaryPattern(
                primaryPattern.Value,
                currentUser);
        }
        else
        {
            movement.AutoResolvePrimaryPattern(currentUser);
        }
    }
}
