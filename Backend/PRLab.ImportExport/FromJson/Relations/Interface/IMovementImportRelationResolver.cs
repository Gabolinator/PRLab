using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.ImportExport.FromJson.Dtos.Movement;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IMovementImportRelationResolver
{
    void ApplyRelations(
        Movement movement,
        MovementImportJsonDto seedDto,
        MovementSeedCatalogs catalogs,
        User seedUser,
        ImportExecutionOptions options,
        bool includeVariant = false);
}