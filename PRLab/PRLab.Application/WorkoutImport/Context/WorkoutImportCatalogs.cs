using PRLab.Application.Models.DB.Seeding.Catalog;

namespace PRLab.Application.WorkoutImport.Context;

public sealed record WorkoutImportCatalogs(
    ExerciseSeedCatalog Exercises,
    EquipmentSeedCatalog Equipment);