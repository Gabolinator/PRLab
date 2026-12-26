using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.Import;
using PRLab.Common.Logging;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.EntitySeeders;

public sealed class MovementCategorySeeder(
    PRLabPgDBContext db,
    ISystemUserProvider userService,
    IMovementCategorySeedFactory seedFactory,
    IAppLogger logger) : EntitySeederBase(db, logger)
{
    public override string Name => "DevelopmentMovementCategorySeed";

    public override string Version => "1.0.0";

    public override EntityType EntityType => EntityType.MovementCategory;

    public override User SeedUser => userService.GetSystemAdminUser("Seed");

    protected override async Task<IReadOnlyList<SeedChange>> SeedEntityAsync(SeedExecutionOptions options, CancellationToken ct)
    {
        var seedItems = seedFactory.CreateInitialData(options);
        var changes = new List<SeedChange>();
        foreach (var item in seedItems)
        {
            if (item.Action == ImportOperation.Ignore)
            {
                continue;
            }

            var existing = await MovementCategoryImportUpsert.FindExistingAsync(db, item.Entity, track: true, ct);
            ValidateSeedOperation(item.Action, existing is not null, item.Key);
            if (existing is not null && item.Action != ImportOperation.CreateIfMissing)
            {
                logger.Log($"Seeder Updating - {EntityType} : {item.Entity.NameKey}");
            }

            // Configured seeding retains its historical description update and audit behavior.
            var operation = await MovementCategoryImportUpsert.ApplyAsync(db, item, existing, () => SeedUser, compareDescription: false, ct);
            if (operation == EntityImportStatus.Create)
            {
                logger.Log($"Seeded - {EntityType} : {item.Entity.NameKey}");
                changes.Add(new SeedChange(item.Entity.NameKey, SeedChangeType.Created));
            }
            else if (operation == EntityImportStatus.Update)
            {
                changes.Add(new SeedChange(item.Entity.NameKey, SeedChangeType.Updated));
            }
        }
        return changes;
    }
}