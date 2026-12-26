using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

internal static class MovementCategoryImportUpsert
{
    public static Task<MovementCategory?> FindExistingAsync(PRLabPgDBContext db, MovementCategory entity, bool track, CancellationToken ct)
    {
        var query = track ? db.MovementCategories.ForFullWrite() : db.MovementCategories.ForFullRead();
        return query.FirstOrDefaultAsync(existing => existing.NameKey == entity.NameKey, ct);
    }

    public static EntityImportStatus DetermineAndApply(EntityImportCandidate<MovementCategory> item, MovementCategory? existing, Func<User> seedUser, bool compareDescription)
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

        var update = MovementCategoryUpdate.FromMovementCategory(item.Entity, null, seedUser());
        if (compareDescription && existing.Name == item.Entity.Name && existing.NameKey == item.Entity.NameKey &&
            existing.BaseMovementCategory == item.Entity.BaseMovementCategory &&
            !existing.Description.WouldChangeContent(update.Description!.Content, update.Description.Language))
        {
            return EntityImportStatus.Unchanged;
        }

        return existing.Update(update) ? EntityImportStatus.Update : EntityImportStatus.Unchanged;
    }

    public static async Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<MovementCategory> item, MovementCategory? existing,
        Func<User> seedUser, bool compareDescription, CancellationToken ct)
    {
        var operation = DetermineAndApply(item, existing, seedUser, compareDescription);
        if (operation == EntityImportStatus.Create)
        {
            await db.MovementCategories.AddAsync(item.Entity, ct);
        }
        return operation;
    }
}
