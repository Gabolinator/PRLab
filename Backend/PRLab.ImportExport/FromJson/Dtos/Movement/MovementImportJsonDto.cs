using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Dtos.Movement;

public sealed record MovementImportJsonDto : EntityImportData
{

    public IReadOnlyList<string>? Aliases { get; init; }

    public EntityReferenceJsonDto Category { get; init; } = new();

    public DescriptionImportJsonDto? Description { get; init; }

    public WorkTargetType DefaultWorkTargetType { get; init; }

    public IReadOnlyList<WorkTargetType> AllowedWorkTargetTypes { get; init; } = [];

    public IReadOnlyList<LoadTargetType> AllowedLoadTargetTypes { get; init; } = [];

    public IReadOnlyList<MovementEquipmentRequirementImportJsonDto> EquipmentRequirements { get; init; } = [];

    public IReadOnlyList<MovementMuscleImportJsonDto> Muscles { get; init; } = [];

    public MovementPattern? PrimaryPattern { get; init; }

    public IReadOnlyList<MovementPattern> Patterns { get; init; } = [];
    
    public MovementTechnique? Technique { get; init; }

    public IReadOnlyList<MovementExecutionPositionImportJsonDto> ExecutionPositions { get; init; } = [];

    public IReadOnlyList<MovementDefaultExecutionPositionImportJsonDto> DefaultExecutionPositions { get; init; } = [];

    public MovementLaterality Laterality { get; init; } = MovementLaterality.Bilateral;

    public EntityReferenceJsonDto? VariantOf { get; init; }

    public static MovementImportJsonDto FromMovement(Domain.Model.Entity.Movement movement)
        => FromMovement(movement, null);

    internal static MovementImportJsonDto FromMovement(Domain.Model.Entity.Movement movement, MovementSeedCatalogs? catalogs)
    {
        ArgumentNullException.ThrowIfNull(movement);

        return new MovementImportJsonDto
        {
            Id = movement.Id.Value,
            Name = movement.Name,
            Aliases = movement.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray(),
            NameKey = movement.NameKey,
            Category = EntityReferenceJsonDto.FromCategory(catalogs?.MovementCategory.GetRequiredById(movement.MovementCategoryId) ?? movement.MovementCategory),
            Description = movement.Description is null
                ? null
                : DescriptionImportJsonDto.FromDescription(movement.Description),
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
                .Select(group => new MovementEquipmentRequirementImportJsonDto
                {
                    GroupKey = group.Key.GroupKey,
                    Kind = group.Key.Kind,
                    Options = group
                        .Select(equipmentRequirement =>
                            EntityReferenceJsonDto.FromEquipment(catalogs?.Equipment.GetRequiredById(equipmentRequirement.EquipmentId) ?? equipmentRequirement.Equipment))
                        .OrderBy(equipment => equipment.NameKey)
                        .ToList()
                })
                .ToList(),
            Muscles = movement.Muscles
                .Select(assignment => catalogs is null ? MovementMuscleImportJsonDto.FromMovementMuscle(assignment) : new MovementMuscleImportJsonDto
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
                .Select(MovementExecutionPositionImportJsonDto.FromPosition)
                .ToArray(),
            DefaultExecutionPositions = movement.DefaultExecutionPositions
                .OrderBy(entry => entry.Intent)
                .Select(entry => new MovementDefaultExecutionPositionImportJsonDto(entry.Intent, entry.PositionId.Value))
                .ToArray(),
            VariantOf = movement.VariantOfId is { } parentId && catalogs?.Movement is { } parents
                ? EntityReferenceJsonDto.FromMovement(parents.GetRequiredById(parentId))
                : movement.VariantOf is not null ? EntityReferenceJsonDto.FromMovement(movement.VariantOf) : null,
            Origin = movement.Ownership.Origin,
            OwnerUserId = movement.Ownership.OwnerUserId?.Value,
            Action = ImportOperation.Ignore,
            VisibilityScope = movement.Visibility.Scope
        };
    }
}
