using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IWorkoutImportRelationResolver
{
    void ApplyRelations(
        Workout exercise,
        WorkoutImportJsonDto seedDto,
        ExerciseSeedCatalog catalog,
        ImportExecutionOptions options,
        User seedUser,
        EquipmentSeedCatalog? equipment = null);
}
