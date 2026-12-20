using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Movement;

public sealed record MovementPostDTO
{
    public required string Name { get; init; }

    public required Guid MovementCategoryId { get; init; }

    public DescriptionPostDTO? Descriptor { get; init; }

    public required WorkTargetType DefaultWorkTargetType { get; init; }

    public IReadOnlyList<WorkTargetType> AllowedWorkTargetTypes { get; init; } = [];
    public IReadOnlyList<LoadTargetType>? AllowedLoadTargetTypes { get; init; }
    public IReadOnlyList<string>? Aliases { get; init; }

    public IReadOnlyList<MovementEquipmentRequirementPostDTO> EquipmentRequirements { get; init; } = [];

    public IReadOnlyList<MovementMusclePostDTO> Muscles { get; init; } = [];

    public MovementPattern? PrimaryPattern { get; init; }

    public IReadOnlyList<MovementPattern> Patterns { get; init; } = [];

    public MovementLaterality Laterality { get; init; }

    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(MovementTechnique))]
    public MovementTechnique? Technique { get; init; }

    public Guid? VariantOfMovementId { get; init; }

    public IReadOnlyList<MovementExecutionPositionWriteDTO> ExecutionPositions { get; init; } = [];

    public string? DefaultPausePositionName { get; init; }

    public IReadOnlyList<MovementDefaultExecutionPositionPostDTO> DefaultExecutionPositions { get; init; } = [];

    public required VisibilityScope Visibility { get; init; }

}
