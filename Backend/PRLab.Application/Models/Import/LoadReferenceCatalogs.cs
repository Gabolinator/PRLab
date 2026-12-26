using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;

namespace PRLab.Application.Models.Import;

public sealed record LoadReferenceCatalogs(ExerciseSeedCatalog Exercises, MovementSeedCatalog Movements);
