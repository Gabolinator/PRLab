using PRLab.API.DTO.Shared.Movement;
using PRLab.API.DTO.Shared.MovementCategory;
using PRLab.API.DTO.Shared.Muscle;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Movement;

public sealed record MovementGetDTO(
    Guid Id,
    string Name,
    DescriptionGetDTO Description,
    MovementCategorySummaryDTO? Category,
    WorkTargetType DefaultWorkTargetType,
    IReadOnlyList<WorkTargetType> AllowedWorkTargetTypes,
    IReadOnlyList<MovementEquipmentRequirementGetDTO> EquipmentRequirements,
    IReadOnlyList<MuscleSummaryDTO> PrimaryMuscles,
    IReadOnlyList<MuscleSummaryDTO> SecondaryMuscles,
    MovementPattern? PrimaryPattern,
    IReadOnlyList<MovementPattern> Patterns,
    MovementLaterality Laterality,
    MovementSummaryDTO? VariantOfMovement,
    VisibilityScope Visibility)
{
    public MovementTechnique? Technique { get; init; }

    public IReadOnlyList<string> Aliases { get; init; } = [];
    public IReadOnlyList<LoadTargetType> AllowedLoadTargetTypes { get; init; } = [];
    public IReadOnlyList<MuscleSummaryDTO> StabilizerMuscles { get; init; } = [];
    public IReadOnlyList<MovementSummaryDTO> Variants { get; init; } = [];

    public IReadOnlyList<MovementExecutionPositionGetDTO> ExecutionPositions { get; init; } = [];

    public Guid? DefaultPausePositionId { get; init; }

    public IReadOnlyList<MovementDefaultExecutionPositionGetDTO> DefaultExecutionPositions { get; init; } = [];

    public bool SupportsPause { get; init; }

    public bool SupportsIsometricHold { get; init; }
}
