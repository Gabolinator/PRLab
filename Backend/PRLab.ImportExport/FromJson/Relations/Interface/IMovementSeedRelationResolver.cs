using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.ImportExport.FromJson.Dtos.Movement;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IMovementSeedRelationResolver
{
    void ApplyRelations(
        Movement movement,
        MovementSeedJsonDto seedDto,
        MovementSeedCatalogs catalogs,
        User seedUser,
        SeedExecutionOptions options,
        bool includeVariant = false);
}