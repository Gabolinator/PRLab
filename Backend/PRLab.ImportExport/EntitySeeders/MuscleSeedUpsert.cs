using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

internal static class MuscleSeedUpsert
{
    public static Task<Muscle?> FindExistingAsync(
        PRLabPgDBContext db, Muscle muscle, bool track, CancellationToken ct)
    {
        var query = track ? db.Muscles.ForFullWrite() : db.Muscles.ForFullRead();
        return query.WithAliases().FirstOrDefaultAsync(existing => existing.NameKey == muscle.NameKey, ct);
    }

    // The supplied existing entity may be a detached projection for preview or a tracked entity for persistence.
    public static SeedImportStatus DetermineAndApply(SeedItem<Muscle> item, Muscle? existing, Func<User> seedUser)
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

        var seed = item.Entity;
        var update = MuscleUpdate.FromMuscle(seed, null, seedUser());
        var changed = existing.Name != seed.Name || existing.BodySection != seed.BodySection ||
            (update.LatinNameWasProvided && existing.LatinName != seed.LatinName) ||
            existing.Description.WouldChangeContent(update.DescriptionUpdate!.Content, update.DescriptionUpdate.Language);
        if (changed) existing.Update(update);
        changed |= existing.ReplaceFunctions(seed.Functions.Select(value => new MuscleFunctionDefinition(value.Function, value.Role)).ToArray(), seedUser());
        var aliasesChanged = SeedAliases.AddMissing(
            existing.Aliases.Select(relation => relation.Alias),
            item.Entity.Aliases.Select(relation => relation.Alias),
            existing.AddAlias);

        return changed || aliasesChanged ? SeedImportStatus.Update : SeedImportStatus.Unchanged;
    }

    public static async Task<SeedImportStatus> ApplyAsync(
        PRLabPgDBContext db, SeedItem<Muscle> item, Muscle? existing, Func<User> seedUser, CancellationToken ct)
    {
        var operation = DetermineAndApply(item, existing, seedUser);
        if (operation == SeedImportStatus.Create)
        {
            await db.Muscles.AddAsync(item.Entity, ct);
        }

        return operation;
    }
}
