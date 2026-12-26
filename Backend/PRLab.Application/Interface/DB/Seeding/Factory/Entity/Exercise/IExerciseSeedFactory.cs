using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;

namespace PRLab.Application.Interface.DB.Seeding.Factory.Entity.Exercise;

public interface IExerciseSeedFactory
{
    IReadOnlyList<EntityImportCandidate<Domain.Model.Entity.Exercise>> CreateInitialData(
        SeedExecutionOptions options,
        MovementSeedCatalog catalog, EquipmentSeedCatalog? equipment = null);
}