using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.Import;

/// <summary>Prepares and executes manual equipment imports independently of configured seeder history.</summary>
public sealed class EquipmentInteractiveImport(
    DbContextOptions<PRLabPgDBContext> dbOptions,
    ISystemUserProvider userService,
    IAppLogger logger)
{
    public async Task<EquipmentImportPreview> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(options);
        ct.ThrowIfCancellationRequested();

        await using var db = new PRLabPgDBContext(dbOptions);
        var preparation = await PrepareAsync(db, json, options, ct);
        return new EquipmentImportPreview(preparation.Items.Select(item => item.Preview).ToArray(), preparation.Errors);
    }

    public async Task<EquipmentImportExecutionResult> ExecuteAsync(
        string json, SeedExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(options);
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(selectedItemIds);

        var selection = selectedItemIds.ToHashSet(StringComparer.Ordinal);
        Preparation? preparation = null;
        await using var strategyContext = new PRLabPgDBContext(dbOptions);
        var strategy = strategyContext.Database.CreateExecutionStrategy();

        try
        {
            return await strategy.ExecuteAsync(async _ =>
            {
                await using var db = new PRLabPgDBContext(dbOptions);
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                preparation = await PrepareAsync(db, json, options, ct);

                var errors = ValidateSelection(preparation, selection);
                if (errors.Count > 0)
                {
                    return Rejected(preparation, selection, errors);
                }

                var results = new List<EquipmentImportItem>();
                foreach (var item in preparation.Items)
                {
                    ct.ThrowIfCancellationRequested();
                    if (!selection.Contains(item.Preview.ItemId))
                    {
                        results.Add(item.Preview with { Status = SeedImportStatus.NotSelected });
                        continue;
                    }

                    if (item.Preview.Status == SeedImportStatus.Ignored)
                    {
                        results.Add(item.Preview);
                        continue;
                    }

                    var seed = item.Seed!;
                    var existing = await EquipmentSeedUpsert.FindExistingAsync(db, seed.Entity, track: true, ct);
                    var before = existing is null ? null : Snapshot(existing);
                    var actual = await EquipmentSeedUpsert.ApplyAsync(db, seed, existing, SeedUser, ct);
                    if (actual != item.Preview.Status || before?.Equipment.Id != item.Preview.Existing?.Equipment.Id)
                    {
                        return Rejected(preparation, selection, ["The equipment catalog changed during import. Preview and retry."]);
                    }

                    results.Add(item.Preview with
                    {
                        Status = actual,
                        Existing = before,
                        Resolved = Snapshot(existing ?? seed.Entity)
                    });
                }

                await db.SaveChangesAsync(ct);
                try
                {
                    await transaction.CommitAsync(ct);
                }
                catch (DbException exception)
                {
                    // A connection failure during commit can leave the commit outcome unknown.
                    logger.LogError(nameof(EquipmentInteractiveImport), exception.ToString());
                    return Rejected(preparation, selection,
                        ["The database did not confirm the commit. Preview the current catalog before retrying."],
                        SeedImportStatus.OutcomeUnknown);
                }
                return new EquipmentImportExecutionResult(true, results, []);
            }, ct);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or RetryLimitExceededException)
        {
            logger.LogError(nameof(EquipmentInteractiveImport), exception.ToString());
            return Rejected(preparation, selection, ["The import could not be saved. The batch was rejected."]);
        }
    }

    private User SeedUser() => userService.GetSystemAdminUser("Seed");

    private async Task<Preparation> PrepareAsync(
        PRLabPgDBContext db, string json, SeedExecutionOptions options, CancellationToken ct)
    {
        JsonDocument document;
        try
        {
            document = JsonEquipmentSeedFactory.ParseSeedDocument(json);
        }
        catch (JsonException exception)
        {
            return new Preparation([], [$"Invalid seed JSON: {exception.Message}"]);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return new Preparation([], ["Equipment seed JSON must contain an array of entries."]);
            }

            var fingerprint = ContentFingerprintCalculator.Calculate(json);
            var factory = new JsonEquipmentSeedFactory(userService, new ContentSource(json));
            var items = document.RootElement.EnumerateArray()
                .Select((element, index) => ParseItem(factory, element, index, fingerprint, options))
                .ToList();

            IdentifyDuplicates(items, options);
            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();
                if (item.Preview.Status is SeedImportStatus.Invalid or SeedImportStatus.Conflict)
                {
                    continue;
                }

                await ResolveAsync(db, item, options, ct);
            }

            return new Preparation(items, []);
        }
    }

    private static PreparedItem ParseItem(
        JsonEquipmentSeedFactory factory, JsonElement element, int index, string fingerprint, SeedExecutionOptions options)
    {
        var preview = new EquipmentImportItem(
            $"{fingerprint}:{index.ToString(CultureInfo.InvariantCulture)}", index, element.GetRawText(), null, null,
            SeedImportStatus.Invalid, null, null, [], []);

        try
        {
            var dto = JsonEquipmentSeedFactory.DeserializeItem(element)
                ?? throw new InvalidOperationException("Equipment seed entry cannot be null.");
            var effectiveAction = options.ResolveAction(dto.Action);
            preview = preview with { Input = dto, EffectiveAction = effectiveAction };
            if (!Enum.IsDefined(effectiveAction))
            {
                throw new InvalidOperationException("Unknown effective seed action.");
            }

            var seed = factory.ToSeedItem(options, dto);
            if (seed.Entity.Name.Length > 150 || seed.Entity.NameKey.Length > 150)
            {
                throw new InvalidOperationException("Equipment name and normalized name must not exceed 150 characters.");
            }

            if (seed.Entity.Description.Translations.Any(translation => translation.Content?.Length > 2000))
            {
                throw new InvalidOperationException("Equipment description must not exceed 2000 characters.");
            }

            return new PreparedItem(preview with { Status = SeedImportStatus.Unchanged }, seed);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            return new PreparedItem(preview with { Errors = [exception.Message] }, null);
        }
    }

    private static void IdentifyDuplicates(IReadOnlyList<PreparedItem> items, SeedExecutionOptions options)
    {
        var namedItems = items.Where(item => !string.IsNullOrWhiteSpace(item.Preview.Input?.Name));
        var names = namedItems.GroupBy(item => FormatingUtilities.NormalizeNameKey(item.Preview.Input!.Name));
        foreach (var group in names.Where(group => group.Count() > 1))
        {
            foreach (var item in group)
            {
                AddConflict(item, $"Duplicate equipment name key '{group.Key}' in the import.");
            }
        }

        if (!options.IgnoreTopLevelIds)
        {
            var identified = items.Where(item => item.Preview.Input?.Id.HasValue == true);
            foreach (var group in identified.GroupBy(item => item.Preview.Input!.Id!.Value).Where(group => group.Count() > 1))
            {
                foreach (var item in group)
                {
                    AddConflict(item, $"Duplicate equipment ID '{group.Key}' in the import.");
                }
            }
        }
    }

    private async Task ResolveAsync(PRLabPgDBContext db, PreparedItem item, SeedExecutionOptions options, CancellationToken ct)
    {
        var seed = item.Seed!;
        var existing = await EquipmentSeedUpsert.FindExistingAsync(db, seed.Entity, track: false, ct);
        var before = existing is null ? null : Snapshot(existing);
        item.Preview = item.Preview with { Existing = before };

        if (!options.IgnoreTopLevelIds && item.Preview.Input!.Id is Guid suppliedId)
        {
            var id = EquipmentId.FromGuid(suppliedId);
            if (existing is not null && existing.Id != id)
            {
                AddConflict(item, "The normalized name matches an existing equipment with a different ID.");
                return;
            }

            if (existing is null && await db.Equipments.AnyAsync(equipment => equipment.Id == id, ct))
            {
                AddConflict(item, "The supplied ID is already assigned to another or deleted equipment.");
                return;
            }
        }

        // Evaluate the existing domain update on a freshly loaded, untracked aggregate.
        var operation = EquipmentSeedUpsert.DetermineAndApply(seed, existing, SeedUser);
        var resolved = existing is not null ? Snapshot(existing) :
            operation == SeedImportStatus.Create ? Snapshot(seed.Entity) : null;
        var changes = FindChangedFields(before, resolved, operation);
        if (operation == SeedImportStatus.Update && changes.Contains(nameof(Equipment.Description)) &&
            await IsSharedDescriptionAsync(db, existing!, ct))
        {
            AddConflict(item, "The description is shared with another entity and cannot be updated independently.");
            return;
        }

        item.Preview = item.Preview with { Status = operation, Resolved = resolved, ChangedFields = changes };
    }

    private static async Task<bool> IsSharedDescriptionAsync(PRLabPgDBContext db, Equipment existing, CancellationToken ct)
    {
        var id = existing.Description.Id;
        return await db.Equipments.AnyAsync(entity => entity.Id != existing.Id && entity.Description.Id == id, ct)
            || await db.Muscles.AnyAsync(entity => entity.Description.Id == id, ct)
            || await db.MovementCategories.AnyAsync(entity => entity.Description.Id == id, ct)
            || await db.Movements.AnyAsync(entity => entity.Description.Id == id, ct)
            || await db.Exercises.AnyAsync(entity => entity.Description.Id == id, ct)
            || await db.Workouts.AnyAsync(entity => entity.Description.Id == id, ct);
    }

    private static EquipmentImportSnapshot Snapshot(Equipment equipment) => new(
        EquipmentSeedJsonDto.FromEquipment(equipment),
        equipment.Description.Translations
            .OrderBy(translation => translation.LanguageCode)
            .Select(DescriptionTranslationSeedJsonDto.FromTranslation)
            .ToArray());

    private static IReadOnlyList<string> FindChangedFields(
        EquipmentImportSnapshot? before, EquipmentImportSnapshot? after, SeedImportStatus operation)
    {
        if (operation != SeedImportStatus.Update || before is null || after is null)
        {
            return [];
        }

        var fields = new List<string>();
        if (before.Equipment.Name != after.Equipment.Name || before.Equipment.NameKey != after.Equipment.NameKey)
        {
            fields.Add(nameof(Equipment.Name));
        }

        if (!before.Translations.SequenceEqual(after.Translations))
        {
            fields.Add(nameof(Equipment.Description));
        }

        if (!before.Equipment.SupportedConfigurationTypes.SequenceEqual(after.Equipment.SupportedConfigurationTypes))
        {
            fields.Add(nameof(Equipment.SupportedConfigurationTypes));
        }

        if (!before.Equipment.Aliases.SequenceEqual(after.Equipment.Aliases))
        {
            fields.Add(nameof(Equipment.Aliases));
        }

        return fields;
    }

    private static void AddConflict(PreparedItem item, string error)
    {
        var status = item.Preview.Status == SeedImportStatus.Invalid ? SeedImportStatus.Invalid : SeedImportStatus.Conflict;
        item.Preview = item.Preview with { Status = status, Errors = [..item.Preview.Errors, error] };
    }

    private static IReadOnlyList<string> ValidateSelection(Preparation preparation, HashSet<string> selection)
    {
        var errors = preparation.Errors.ToList();
        if (selection.Count == 0)
        {
            errors.Add("Select at least one import item.");
        }

        var availableIds = preparation.Items.Select(item => item.Preview.ItemId).ToHashSet(StringComparer.Ordinal);
        if (selection.Except(availableIds).Any())
        {
            errors.Add("One or more selected items do not belong to the supplied import content.");
        }

        if (preparation.Items.Any(item => selection.Contains(item.Preview.ItemId) &&
            item.Preview.Status is SeedImportStatus.Invalid or SeedImportStatus.Conflict))
        {
            errors.Add("The selection contains invalid or conflicting entries.");
        }

        return errors;
    }

    private static EquipmentImportExecutionResult Rejected(
        Preparation? preparation, HashSet<string> selection, IReadOnlyList<string> errors,
        SeedImportStatus uncommittedStatus = SeedImportStatus.NotExecuted)
    {
        var items = preparation?.Items.Select(item => item.Preview with
        {
            Status = !selection.Contains(item.Preview.ItemId)
                ? SeedImportStatus.NotSelected
                : item.Preview.Status is SeedImportStatus.Invalid or SeedImportStatus.Conflict or SeedImportStatus.Ignored
                    ? item.Preview.Status
                    : uncommittedStatus
        }).ToArray() ?? [];

        return new EquipmentImportExecutionResult(false, items, errors);
    }

    private sealed record ContentSource(string Content) : ISeedJsonSource
    {
        public string ReadJson(EntityType entity) => Content;
    }

    private sealed class PreparedItem(EquipmentImportItem preview, SeedItem<Equipment>? seed)
    {
        public EquipmentImportItem Preview { get; set; } = preview;
        public SeedItem<Equipment>? Seed { get; } = seed;
    }

    private sealed record Preparation(IReadOnlyList<PreparedItem> Items, IReadOnlyList<string> Errors);
}
