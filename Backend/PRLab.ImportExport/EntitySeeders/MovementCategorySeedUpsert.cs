using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

internal static class MovementCategorySeedUpsert
{
    public static Task<MovementCategory?> FindExistingAsync(PRLabPgDBContext db, MovementCategory entity, bool track, CancellationToken ct)
    {
        var query = track ? db.MovementCategories.ForFullWrite() : db.MovementCategories.ForFullRead();
        return query.FirstOrDefaultAsync(existing => existing.NameKey == entity.NameKey, ct);
    }

    public static SeedImportStatus DetermineAndApply(SeedItem<MovementCategory> item, MovementCategory? existing, Func<User> seedUser, bool compareDescription)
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

        var update = MovementCategoryUpdate.FromMovementCategory(item.Entity, null, seedUser());
        if (compareDescription && existing.Name == item.Entity.Name && existing.NameKey == item.Entity.NameKey &&
            existing.BaseMovementCategory == item.Entity.BaseMovementCategory &&
            !existing.Description.WouldChangeContent(update.Description!.Content, update.Description.Language))
        {
            return SeedImportStatus.Unchanged;
        }

        return existing.Update(update) ? SeedImportStatus.Update : SeedImportStatus.Unchanged;
    }

    public static async Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<MovementCategory> item, MovementCategory? existing,
        Func<User> seedUser, bool compareDescription, CancellationToken ct)
    {
        var operation = DetermineAndApply(item, existing, seedUser, compareDescription);
        if (operation == SeedImportStatus.Create)
        {
            await db.MovementCategories.AddAsync(item.Entity, ct);
        }
        return operation;
    }
}
