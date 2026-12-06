using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Enum.Movement;

using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;

namespace PRLab.Application.WorkoutImport.Model.Reference;

public sealed record WorkoutImportExerciseReference
{
    public required ExerciseId Id { get; init; }

    public required string Name { get; init; }

    public required string NameKey { get; init; }

    public MovementId? SingleMovementFamilyId { get; init; }

    public MovementTechnique? SingleMovementTechnique { get; init; }

    public MovementLaterality? SingleMovementLaterality { get; init; }

    public IReadOnlyList<string> Aliases { get; init; } = [];

    public WorkTargetType? DefaultWorkTargetType { get; init; }

    public IReadOnlyCollection<WorkTargetType>? AllowedWorkTargetTypes { get; init; }

    public IReadOnlyCollection<LoadTargetType>? AllowedLoadTargetTypes { get; init; }

    public IReadOnlyList<EquipmentId> EquipmentIds { get; init; } = [];
}
