using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IWorkoutSeedRelationResolver
{
    void ApplyRelations(
        Workout exercise,
        WorkoutSeedJsonDto seedDto,
        ExerciseSeedCatalog catalog,
        SeedExecutionOptions options,
        User seedUser,
        EquipmentSeedCatalog? equipment = null);
}
