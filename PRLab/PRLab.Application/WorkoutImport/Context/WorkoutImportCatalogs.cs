using PRLab.Application.Models.DB.Seeding.Catalog;

using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.Context;

public sealed record WorkoutImportCatalogs(
    ExerciseSeedCatalog Exercises,
    EquipmentSeedCatalog Equipment)
{
    public IReadOnlyList<Movement> PositionMappingMovements { get; init; } = [];

    public IReadOnlyDictionary<(MovementId MovementId, string Selector), MovementExecutionPositionId> ExecutionPositions { get; init; } =
        new Dictionary<(MovementId, string), MovementExecutionPositionId>();
}
