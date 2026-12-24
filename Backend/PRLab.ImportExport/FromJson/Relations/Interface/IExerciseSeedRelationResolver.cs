using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IExerciseSeedRelationResolver
{
    void ApplyRelations(
        Exercise exercise,
        ExerciseSeedJsonDto seedDto,
        MovementSeedCatalog catalog,
        SeedExecutionOptions options,
        User seedUser,
        EquipmentSeedCatalog? equipment = null);
}