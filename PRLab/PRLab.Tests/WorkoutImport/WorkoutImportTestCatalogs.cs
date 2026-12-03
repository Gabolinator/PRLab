using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Tests.WorkoutImport;

internal static class WorkoutImportTestCatalogs
{
    public static WorkoutImportCatalogs CreateEmpty() => Create();

    public static WorkoutImportCatalogs Create(
        IReadOnlyCollection<Exercise>? exercises = null,
        IReadOnlyCollection<Equipment>? equipment = null) =>
        new(
            new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>(
                exercises ?? [],
                exercise => exercise.Id,
                exercise => exercise.NameKey)),
            new EquipmentSeedCatalog(new EntityCatalog<EquipmentId, Equipment>(
                equipment ?? [],
                item => item.Id,
                item => item.NameKey)));
}
