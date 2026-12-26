using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.ImportExport.Development.Factory;

public sealed class DevelopmentMovementCategorySeedFactory(ISystemUserProvider userService) : IMovementCategorySeedFactory
{
    private User SeedUser => userService.GetSystemAdminUser("Seed");

    public IReadOnlyList<EntityImportCandidate<MovementCategory>> CreateInitialData(SeedExecutionOptions options)
    {
        
        // ignore options here 
        var movementCategories = new List<MovementCategory>();

        var bodyweightCategory = MovementCategory.NewBuiltIn(
            "Bodyweight",
            BaseMovementCategory.BodyWeight,
            Description.New("Movements performed mainly with body weight."),
            SeedUser
        );

        var weightliftingCategory = MovementCategory.NewBuiltIn(
            "Weightlifting",
            BaseMovementCategory.Resistance,
            Description.New("Movements performed with external loads."),
            SeedUser
        );

        movementCategories.Add(bodyweightCategory);
        movementCategories.Add(weightliftingCategory);

        return movementCategories
            .Select(movementCategory =>
                new EntityImportCandidate<MovementCategory>(
                    SeedKeyGenerator.GenerateMovementCategoryKey(movementCategory),
                    movementCategory,
                    ImportOperation.CreateIfMissing))
            .ToList();
    }
}