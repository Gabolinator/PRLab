using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

internal static class EquipmentSeedUpsert
{
    public static Task<Equipment?> FindExistingAsync(
        PRLabPgDBContext db, Equipment equipment, bool track, CancellationToken ct)
    {
        var query = track ? db.Equipments.ForFullWrite() : db.Equipments.ForFullRead();
        return query.WithAliases().FirstOrDefaultAsync(existing => existing.NameKey == equipment.NameKey, ct);
    }

    // The supplied existing entity may be a detached projection for preview or a tracked entity for persistence.
    public static SeedImportStatus DetermineAndApply(SeedItem<Equipment> item, Equipment? existing, Func<User> seedUser)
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

        var changed = existing.Update(EquipmentUpdate.FromEquipment(item.Entity, null, seedUser()));
        var aliasesChanged = SeedAliases.AddMissing(
            existing.Aliases.Select(relation => relation.Alias),
            item.Entity.Aliases.Select(relation => relation.Alias),
            existing.AddAlias);

        return changed || aliasesChanged ? SeedImportStatus.Update : SeedImportStatus.Unchanged;
    }

    public static async Task<SeedImportStatus> ApplyAsync(
        PRLabPgDBContext db, SeedItem<Equipment> item, Equipment? existing, Func<User> seedUser, CancellationToken ct)
    {
        var operation = DetermineAndApply(item, existing, seedUser);
        if (operation == SeedImportStatus.Create)
        {
            await db.Equipments.AddAsync(item.Entity, ct);
        }

        return operation;
    }
}
