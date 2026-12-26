using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Dtos.Movement;

public sealed record MovementSeedJsonDto
{
    public Guid? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<string>? Aliases { get; init; }

    public string NameKey { get; init; } = string.Empty;

    public SeedEntityReferenceJsonDto Category { get; init; } = new();

    public DescriptionSeedJsonDto? Description { get; init; }

    public WorkTargetType DefaultWorkTargetType { get; init; }

    public IReadOnlyList<WorkTargetType> AllowedWorkTargetTypes { get; init; } = [];

    public IReadOnlyList<LoadTargetType> AllowedLoadTargetTypes { get; init; } = [];

    public IReadOnlyList<MovementEquipmentRequirementSeedJsonDto> EquipmentRequirements { get; init; } = [];

    public IReadOnlyList<MovementMuscleSeedJsonDto> Muscles { get; init; } = [];

    public MovementPattern? PrimaryPattern { get; init; }

    public IReadOnlyList<MovementPattern> Patterns { get; init; } = [];
    
    public MovementTechnique? Technique { get; init; }

    public IReadOnlyList<MovementExecutionPositionSeedJsonDto> ExecutionPositions { get; init; } = [];

    public IReadOnlyList<MovementDefaultExecutionPositionSeedJsonDto> DefaultExecutionPositions { get; init; } = [];

    public MovementLaterality Laterality { get; init; } = MovementLaterality.Bilateral;

    public SeedEntityReferenceJsonDto? VariantOf { get; init; }

    public DataOrigin Origin { get; init; } = DataOrigin.BuiltIn;

    public Guid? OwnerUserId { get; init; }
    
    public VisibilityScope? VisibilityScope { get; init; }

    public SeedAction Action { get; init; } = SeedAction.Ignore;

    public static MovementSeedJsonDto FromMovement(Domain.Model.Entity.Movement movement)
        => FromMovement(movement, null);

    internal static MovementSeedJsonDto FromMovement(Domain.Model.Entity.Movement movement, MovementSeedCatalogs? catalogs)
    {
        ArgumentNullException.ThrowIfNull(movement);

        return new MovementSeedJsonDto
        {
            Id = movement.Id.Value,
            Name = movement.Name,
            Aliases = movement.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray(),
            NameKey = movement.NameKey,
            Category = SeedEntityReferenceJsonDto.FromCategory(catalogs?.MovementCategory.GetRequiredById(movement.MovementCategoryId) ?? movement.MovementCategory),
            Description = movement.Description is null
                ? null
                : DescriptionSeedJsonDto.FromDescription(movement.Description),
            DefaultWorkTargetType = movement.DefaultWorkTargetType,
            AllowedWorkTargetTypes = movement.AllowedWorkTargets
                .Select(allowedWorkTarget => allowedWorkTarget.TargetType)
                .OrderBy(targetType => targetType)
                .ToList(),
            AllowedLoadTargetTypes = movement.AllowedLoadTargetTypes.ToArray(),
            EquipmentRequirements = movement.EquipmentRequirements
                .GroupBy(equipmentRequirement => new
                {
                    equipmentRequirement.GroupKey,
                    equipmentRequirement.Kind
                })
                .OrderBy(group => group.Key.Kind)
                .ThenBy(group => group.Key.GroupKey)
                .Select(group => new MovementEquipmentRequirementSeedJsonDto
                {
                    GroupKey = group.Key.GroupKey,
                    Kind = group.Key.Kind,
                    Options = group
                        .Select(equipmentRequirement =>
                            SeedEntityReferenceJsonDto.FromEquipment(catalogs?.Equipment.GetRequiredById(equipmentRequirement.EquipmentId) ?? equipmentRequirement.Equipment))
                        .OrderBy(equipment => equipment.NameKey)
                        .ToList()
                })
                .ToList(),
            Muscles = movement.Muscles
                .Select(assignment => catalogs is null ? MovementMuscleSeedJsonDto.FromMovementMuscle(assignment) : new MovementMuscleSeedJsonDto
                {
                    Id = assignment.MuscleId.Value,
                    Name = catalogs.Muscle.GetRequiredById(assignment.MuscleId).Name,
                    NameKey = catalogs.Muscle.GetRequiredById(assignment.MuscleId).NameKey,
                    Role = assignment.Role
                })
                .OrderBy(muscle => muscle.Role)
                .ThenBy(muscle => muscle.NameKey)
                .ToList(),
            PrimaryPattern = movement.PrimaryPattern,
            Patterns = movement.Patterns
                .Select(pattern => pattern.Pattern)
                .OrderBy(pattern => pattern)
                .ToList(),
            Laterality = movement.Laterality,
            Technique = movement.Technique,
            ExecutionPositions = movement.ExecutionPositions
                .OrderBy(position => position.NameKey, StringComparer.Ordinal)
                .Select(MovementExecutionPositionSeedJsonDto.FromPosition)
                .ToArray(),
            DefaultExecutionPositions = movement.DefaultExecutionPositions
                .OrderBy(entry => entry.Intent)
                .Select(entry => new MovementDefaultExecutionPositionSeedJsonDto(entry.Intent, entry.PositionId.Value))
                .ToArray(),
            VariantOf = movement.VariantOfId is { } parentId && catalogs?.Movement is { } parents
                ? SeedEntityReferenceJsonDto.FromMovement(parents.GetRequiredById(parentId))
                : movement.VariantOf is not null ? SeedEntityReferenceJsonDto.FromMovement(movement.VariantOf) : null,
            Origin = movement.Ownership.Origin,
            OwnerUserId = movement.Ownership.OwnerUserId?.Value,
            Action = SeedAction.Ignore,
            VisibilityScope = movement.Visibility.Scope
        };
    }
}
