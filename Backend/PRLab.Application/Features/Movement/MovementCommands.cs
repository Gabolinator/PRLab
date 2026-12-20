using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Movement;

public sealed record MovementEquipmentInput(string GroupKey, EquipmentRequirementKind Kind, IReadOnlyList<EquipmentId> EquipmentIds);
public sealed record MovementMuscleInput(MuscleId MuscleId, MuscleRole Role);
public sealed record MovementPositionInput(string Name, MovementPositionType PositionType, bool SupportsPause, bool SupportsIsometricHold);
public sealed record MovementDefaultPositionInput(RepPositionExecutionIntent Intent, string PositionName);

public sealed record CreateMovementCommand : IRequest<Result<MovementEntity>>
{
    public required string Name { get; init; }
    public required MovementCategoryId MovementCategoryId { get; init; }
    public string? DescriptionContent { get; init; }
    public required WorkTargetType DefaultWorkTargetType { get; init; }
    public IReadOnlyList<WorkTargetType> AllowedWorkTargetTypes { get; init; } = [];
    public IReadOnlyList<LoadTargetType>? AllowedLoadTargetTypes { get; init; }
    public IReadOnlyList<string>? Aliases { get; init; }
    public IReadOnlyList<MovementEquipmentInput> EquipmentRequirements { get; init; } = [];
    public IReadOnlyList<MovementMuscleInput> Muscles { get; init; } = [];
    public MovementPattern? PrimaryPattern { get; init; }
    public IReadOnlyList<MovementPattern> Patterns { get; init; } = [];
    public MovementLaterality Laterality { get; init; }
    public MovementTechnique? Technique { get; init; }
    public MovementId? VariantOfMovementId { get; init; }
    public IReadOnlyList<MovementPositionInput> ExecutionPositions { get; init; } = [];
    public string? DefaultPausePositionName { get; init; }
    public IReadOnlyList<MovementDefaultPositionInput> DefaultExecutionPositions { get; init; } = [];
    public required VisibilityScope Visibility { get; init; }
}

public sealed record UpdateMovementCommand(MovementId Id, MovementUpdate Update) : IRequest<Result<MovementEntity>>;
