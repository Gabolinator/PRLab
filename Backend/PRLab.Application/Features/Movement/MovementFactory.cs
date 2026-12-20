using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Movement;

public static class MovementFactory
{
    public static MovementEntity Create(CreateMovementCommand request, User user)
    {
        var movement = MovementEntity.NewUserCreated(
            name: request.Name,
            movementCategoryId: request.MovementCategoryId,
            description: request.DescriptionContent,
            owner: user,
            defaultWorkTargetType: request.DefaultWorkTargetType,
            laterality: request.Laterality,
            technique: request.Technique,
            allowedWorkTargetTypes: request.AllowedWorkTargetTypes,
            visibilityScope: request.Visibility);

        movement.UpdateAliases(request.Aliases ?? []);
        if (request.AllowedLoadTargetTypes is not null)
        {
            movement.SetAllowedLoadTargetTypes(request.AllowedLoadTargetTypes, user);
        }

        foreach (var requirement in request.EquipmentRequirements ?? [])
        {
            foreach (var equipmentId in requirement.EquipmentIds.Distinct())
            {
                if (requirement.Kind == EquipmentRequirementKind.Optional)
                {
                    movement.AddOptionalEquipment(equipmentId, requirement.GroupKey, user);
                }
                else
                {
                    movement.AddRequiredEquipmentOption(equipmentId, requirement.GroupKey, user);
                }
            }
        }

        foreach (var muscle in (request.Muscles ?? []).DistinctBy(muscle => muscle.MuscleId))
        {
            movement.AddMuscle(muscle.MuscleId, muscle.Role, user);
        }

        foreach (var pattern in (request.Patterns ?? []).Distinct())
        {
            movement.AddPattern(pattern, user);
        }
        if (request.PrimaryPattern is { } primary)
        {
            movement.SetPrimaryPattern(primary, user);
        }
        else
        {
            movement.AutoResolvePrimaryPattern(user);
        }

        if (request.VariantOfMovementId is { } variant)
        {
            movement.MakeVariantOf(variant, user);
        }
        ApplyExecutionPositions(movement, request, user);
        return movement;
    }

    private static void ApplyExecutionPositions(MovementEntity movement, CreateMovementCommand request, User user)
    {
        foreach (var position in request.ExecutionPositions)
        {
            movement.AddExecutionPosition(position.Name, position.PositionType, position.SupportsPause, position.SupportsIsometricHold, user);
        }

        var defaults = request.DefaultExecutionPositions.ToList();
        if (request.DefaultPausePositionName is { } legacyName)
        {
            defaults.Add(new MovementDefaultPositionInput(RepPositionExecutionIntent.Pause, legacyName));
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
}
