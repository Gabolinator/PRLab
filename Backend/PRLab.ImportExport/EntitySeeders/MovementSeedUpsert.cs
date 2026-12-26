using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.DB.Repositories.Entity;

namespace PRLab.ImportExport.EntitySeeders;

internal static class MovementSeedUpsert
{
    public static Task<Movement?> FindExistingAsync(PRLabPgDBContext db, Movement entity, bool track, CancellationToken ct)
    {
        var query = track ? db.Movements.ForFullWrite() : db.Movements.ForFullRead();
        return query.WithAliases().FirstOrDefaultAsync(existing => existing.NameKey == entity.NameKey, ct);
    }

    public static SeedImportStatus DetermineAndApply(SeedItem<Movement> item, Movement? existing, Func<User> seedUser)
    {
        if (item.Action == SeedAction.Ignore)
        {
            return SeedImportStatus.Ignored;
        }
        if (existing is null)
        {
            return SeedImportStatus.Create;
        }
        if (item.Action == SeedAction.CreateIfMissing)
        {
            return SeedImportStatus.Ignored;
        }

        var user = seedUser();
        var update = CreateUpdate(existing, item.Entity, user);
        var changed = existing.Update(update);
        changed |= SeedAliases.AddMissing(existing.Aliases.Select(relation => relation.Alias),
            item.Entity.Aliases.Select(relation => relation.Alias), existing.AddAlias);
        changed |= MovementSeeder.ApplyExecutionPositions(existing, item.Entity, user);
        return changed ? SeedImportStatus.Update : SeedImportStatus.Unchanged;
    }

    public static async Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<Movement> item, Movement? existing,
        Func<User> seedUser, CancellationToken ct)
    {
        var status = DetermineAndApply(item, existing, seedUser);
        if (status == SeedImportStatus.Create)
        {
            await db.Movements.AddAsync(item.Entity, ct);
        }
        else if (status == SeedImportStatus.Update)
        {
            await ValidateReferencesAsync(db, existing!, ct);
        }
        return status;
    }

    public static async Task ValidateReferencesAsync(PRLabPgDBContext db, Movement movement, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        await MovementExecutionReferenceGuard.ValidateChangesAsync(db, movement, ct);
        await EquipmentConfigurationReferences.ValidateAssistanceForMovementAsync(db, movement, ct);
    }

    private static MovementUpdate CreateUpdate(Movement existing, Movement seed, User user)
    {
        // Match the seeder's collection, technique and alias semantics. Variants are resolved in pass two.
        var update = MovementUpdate.FromMovement(seed, null, user, wasTechniqueProvided: seed.Technique.HasValue);
        return new MovementUpdate
        {
            Name = update.Name,
            MovementCategoryId = update.MovementCategoryId,
            Description = existing.Description.WouldChangeContent(update.Description!.Content, update.Description.Language) ? update.Description : null,
            DefaultWorkTargetType = update.DefaultWorkTargetType,
            Laterality = update.Laterality,
            AllowedWorkTargetTypes = update.AllowedWorkTargetTypes,
            AllowedLoadTargetTypes = update.AllowedLoadTargetTypes,
            EquipmentRequirements = update.EquipmentRequirements,
            Muscles = update.Muscles,
            PrimaryPattern = update.PrimaryPattern,
            Patterns = update.Patterns,
            Technique = update.Technique,
            WasTechniqueProvided = update.WasTechniqueProvided,
            UpdatedBy = user
        };
    }
}
