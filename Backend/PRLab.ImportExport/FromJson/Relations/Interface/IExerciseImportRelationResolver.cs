using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IExerciseImportRelationResolver
{
    void ApplyRelations(
        Exercise exercise,
        ExerciseImportJsonDto seedDto,
        MovementSeedCatalog catalog,
        ImportExecutionOptions options,
        User seedUser,
        EquipmentSeedCatalog? equipment = null);
}