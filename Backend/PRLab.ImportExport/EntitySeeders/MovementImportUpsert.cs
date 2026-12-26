using PRLab.Application.Models.Import;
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

internal static class MovementImportUpsert
{
    public static Task<Movement?> FindExistingAsync(PRLabPgDBContext db, Movement entity, bool track, CancellationToken ct)
    {
        var query = track ? db.Movements.ForFullWrite() : db.Movements.ForFullRead();
        return query.WithAliases().FirstOrDefaultAsync(existing => existing.NameKey == entity.NameKey, ct);
    }

    public static EntityImportStatus DetermineAndApply(EntityImportCandidate<Movement> item, Movement? existing, Func<User> seedUser)
    {
        if (item.Action == ImportOperation.Ignore)
        {
            return EntityImportStatus.Ignored;
        }
        if (existing is null)
        {
            return EntityImportStatus.Create;
        }
        if (item.Action == ImportOperation.CreateIfMissing)
        {
            return EntityImportStatus.Ignored;
        }

        var user = seedUser();
        var update = CreateUpdate(existing, item.Entity, user);
        var changed = existing.Update(update);
        changed |= SeedAliases.AddMissing(existing.Aliases.Select(relation => relation.Alias),
            item.Entity.Aliases.Select(relation => relation.Alias), existing.AddAlias);
        changed |= MovementSeeder.ApplyExecutionPositions(existing, item.Entity, user);
        return changed ? EntityImportStatus.Update : EntityImportStatus.Unchanged;
    }

    public static async Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<Movement> item, Movement? existing,
        Func<User> seedUser, CancellationToken ct)
    {
        var status = DetermineAndApply(item, existing, seedUser);
        if (status == EntityImportStatus.Create)
        {
            await db.Movements.AddAsync(item.Entity, ct);
        }
        else if (status == EntityImportStatus.Update)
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
