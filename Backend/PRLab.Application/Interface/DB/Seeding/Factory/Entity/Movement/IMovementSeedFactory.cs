using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;

namespace PRLab.Application.Interface.DB.Seeding.Factory.Entity.Movement;

public interface IMovementSeedFactory
{
    IReadOnlyList<EntityImportCandidate<Domain.Model.Entity.Movement>> CreateInitialData(
        SeedExecutionOptions options,
        MovementSeedCatalogs catalogs);
}