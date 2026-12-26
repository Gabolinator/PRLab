using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;

namespace PRLab.Application.Interface.DB.Seeding.Factory.Entity.Workout;

public interface IWorkoutSeedFactory
{
    public IReadOnlyList<EntityImportCandidate<Domain.Model.Entity.Workout>> CreateInitialData(SeedExecutionOptions options, ExerciseSeedCatalog catalog, EquipmentSeedCatalog? equipment = null);
}