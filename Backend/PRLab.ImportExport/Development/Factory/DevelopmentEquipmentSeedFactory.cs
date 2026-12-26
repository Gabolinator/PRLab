using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;

namespace PRLab.ImportExport.Development.Factory;

public sealed class DevelopmentEquipmentSeedFactory(ISystemUserProvider userService) : IEquipmentSeedFactory
{
    private User SeedUser => userService.GetSystemAdminUser("Seed");

    public IReadOnlyList<EntityImportCandidate<Equipment>> CreateInitialData(SeedExecutionOptions options)
    {
        //we ignore options here
        
        var barbell = Equipment.NewBuiltIn(
            "Barbell",
            Description.New("Long metal bar used for loaded strength training."),
            SeedUser
        );

        var dumbbell = Equipment.NewBuiltIn(
            "Dumbbell",
            Description.New("Short handheld weight used for unilateral or bilateral exercises."),
            SeedUser
        );

        var pullUpBar = Equipment.NewBuiltIn(
            "Pull-up Bar",
            Description.New("Fixed or mounted bar used for pull-ups, hangs, and other bodyweight pulling movements."),
            SeedUser
        );

        var jumpRope = Equipment.NewBuiltIn(
            "Jump Rope",
            Description.New("Rope used for jumping movements, conditioning, coordination, and footwork drills."),
            SeedUser
        );

        return
        [
            new EntityImportCandidate<Equipment>(
                SeedKeyGenerator.GenerateEquipmentKey(barbell),
                barbell,
                ImportOperation.CreateIfMissing),

            new EntityImportCandidate<Equipment>(
                SeedKeyGenerator.GenerateEquipmentKey(dumbbell),
                dumbbell,
                ImportOperation.CreateIfMissing),

            new EntityImportCandidate<Equipment>(
                SeedKeyGenerator.GenerateEquipmentKey(pullUpBar),
                pullUpBar,
                ImportOperation.CreateIfMissing),

            new EntityImportCandidate<Equipment>(
                SeedKeyGenerator.GenerateEquipmentKey(jumpRope),
                jumpRope,
                ImportOperation.CreateIfMissing),
        ];
    }
}