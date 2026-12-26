using PRLab.Application.Models.Import;
using Microsoft.Extensions.Logging;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Exercise;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Utilities;

namespace PRLab.ImportExport.Development.Factory.ExerciseFactory;

public sealed class DevelopmentExerciseSeedFactory(
    ISystemUserProvider userService,
    ILogger<DevelopmentExerciseSeedFactory> logger) : IExerciseSeedFactory
{
    private User SeedUser => userService.GetSystemAdminUser("Seed");

    public IReadOnlyList<EntityImportCandidate<Exercise>> CreateInitialData(
        SeedExecutionOptions options,
        MovementSeedCatalog catalog, EquipmentSeedCatalog? equipment = null)
    {
        
        //ignore options
        try
        {
            var burpeePullUp = Exercise.NewBuiltIn(
                name: "Burpee Pull-Up",
                description: Description.New(
                    "Burpee directly to Pull-Up",
                    (LocalizationHelper.Language?)null),
                createdBy: SeedUser
            );

            var burpee = catalog.GetRequiredByName("Burpee");

            burpeePullUp.AddStep(
                movementId: burpee.Id,
                target: WorkTarget.ForReps(1),
                loadTarget: LoadTarget.BodyWeight(),
                changedBy: SeedUser);

            var pullUp = catalog.GetRequiredByName("Pull Up");

            burpeePullUp.AddStep(
                movementId: pullUp.Id,
                target: WorkTarget.ForReps(1),
                loadTarget: LoadTarget.BodyWeight(),
                changedBy: SeedUser);

            var exercises = new List<Exercise>
            {
                burpeePullUp
            };
            
            var seedItems = exercises
                .Select(exercise =>
                    new EntityImportCandidate<Exercise>(
                        SeedKeyGenerator.GenerateExerciseKey(exercise),
                        exercise,
                        ImportOperation.CreateIfMissing))
                .ToList();
            
            seedItems.AddRange(CreateExerciseFromExistingMovements(catalog));

            return seedItems;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to create development exercise seed data.");

            throw;
        }
    }

    private IReadOnlyList<EntityImportCandidate<Exercise>> CreateExerciseFromExistingMovements(MovementSeedCatalog catalog, EquipmentSeedCatalog? equipment = null)
    {
        var movements = catalog.GetAll();
        var exercises = movements.Select(Exercise.FromMovementBuiltIn);

        return exercises.Select(exercise =>
                new EntityImportCandidate<Exercise>(
                    SeedKeyGenerator.GenerateExerciseKey(exercise),
                    exercise,
                    ImportOperation.CreateIfMissing))
            .ToList();
    }
}