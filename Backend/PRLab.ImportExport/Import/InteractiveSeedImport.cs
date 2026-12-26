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
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Utilities;

using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.Import;

/// <summary>Prepares and executes manual seed imports independently of configured seeder history.</summary>
internal abstract class InteractiveSeedImport<TEntity, TDto>(
    DbContextOptions<PRLabPgDBContext> dbOptions,
    ISystemUserProvider userService,
    IAppLogger logger) where TEntity : class, IDescribed where TDto : class
{
    protected abstract string EntityName { get; }
    protected abstract BaseJsonSeedFactory<TEntity, TDto> CreateFactory(ISeedJsonSource source);
    protected abstract SeedImportIdentity Identity(TDto dto);
    protected abstract TDto ToDto(TEntity entity);
    protected abstract Task<TEntity?> FindExistingAsync(PRLabPgDBContext db, TEntity entity, bool track, CancellationToken ct);
    protected abstract Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct);
    protected abstract SeedImportStatus DetermineAndApply(SeedItem<TEntity> item, TEntity? existing, Func<User> seedUser);
    protected abstract Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<TEntity> item, TEntity? existing, Func<User> seedUser, CancellationToken ct);
    protected abstract IReadOnlyList<string> FindEntityChangedFields(TDto before, TDto after);
    protected virtual Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items, SeedExecutionOptions options, HashSet<string>? selection, CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>([]);
    protected virtual bool MatchesOperation(SeedImportStatus actual, SeedImportItem<TDto> preview) => actual == preview.Status;
    protected virtual Task<BaseJsonSeedFactory<TEntity, TDto>> CreateFactoryAsync(PRLabPgDBContext db, ISeedJsonSource source, CancellationToken ct) => Task.FromResult(CreateFactory(source));
    protected virtual SeedImportSnapshot<TDto>? ExecutionSnapshot(SeedImportItem<TDto> actual, SeedImportItem<TDto> prepared) => prepared.Resolved;
    protected virtual SeedItem<TEntity> CreateSeedItem(BaseJsonSeedFactory<TEntity, TDto> factory, SeedExecutionOptions options, TDto dto) => factory.ToSeedItem(options, dto);
    protected virtual Task SaveChangesAsync(PRLabPgDBContext db, CancellationToken ct) => db.SaveChangesAsync(ct);
    protected ISystemUserProvider UserService => userService;

    public async Task<SeedImportPreview<TDto>> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(options);
        ct.ThrowIfCancellationRequested();

        await using var db = new PRLabPgDBContext(dbOptions);
        var preparation = await PrepareAsync(db, json, options, ct);
        return new SeedImportPreview<TDto>(preparation.Items.Select(item => item.Preview).ToArray(), preparation.Errors);
    }

    public async Task<SeedImportExecutionResult<TDto>> ExecuteAsync(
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

                var results = new List<SeedImportItem<TDto>>();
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
                    var existing = await FindExistingAsync(db, seed.Entity, track: true, ct);
                    var before = existing is null ? null : Snapshot(existing);
                    var actual = await ApplyAsync(db, seed, existing, SeedUser, ct);
                    if (!MatchesOperation(actual, item.Preview) || SnapshotId(before) != SnapshotId(item.Preview.Existing))
                    {
                        return Rejected(preparation, selection, [$"The {EntityName.ToLowerInvariant()} catalog changed during import. Preview and retry."]);
                    }

                    results.Add(item.Preview with
                    {
                        Status = item.Preview.Status,
                        Existing = before,
                        Resolved = Snapshot(existing ?? seed.Entity)
                    });
                }

                var relationErrors = await ResolveRelationsAsync(db, preparation.Items, options, selection, ct);
                if (relationErrors.Count > 0)
                {
                    return Rejected(preparation, selection, relationErrors);
                }
                results = results.Select(result => selection.Contains(result.ItemId)
                    ? result with { Resolved = ExecutionSnapshot(result, preparation.Items.Single(item => item.Preview.ItemId == result.ItemId).Preview) }
                    : result).ToList();
                await SaveChangesAsync(db, ct);
                try
                {
                    await transaction.CommitAsync(ct);
                }
                catch (DbException exception)
                {
                    // A connection failure during commit can leave the commit outcome unknown.
                    logger.LogError(GetType().Name, exception.ToString());
                    return Rejected(preparation, selection,
                        ["The database did not confirm the commit. Preview the current catalog before retrying."],
                        SeedImportStatus.OutcomeUnknown);
                }
                return new SeedImportExecutionResult<TDto>(true, results, []);
            }, ct);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or RetryLimitExceededException or InvalidOperationException or ArgumentException)
        {
            logger.LogError(GetType().Name, exception.ToString());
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
            document = BaseJsonSeedFactory<TEntity, TDto>.ParseSeedDocument(json);
        }
        catch (JsonException exception)
        {
            return new Preparation([], [$"Invalid seed JSON: {exception.Message}"]);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return new Preparation([], [$"{EntityName} seed JSON must contain an array of entries."]);
            }

            var compatibilityError = FindCompatibilityError(document.RootElement);
            if (compatibilityError is not null)
            {
                return new Preparation([], [compatibilityError]);
            }

            var fingerprint = ContentFingerprintCalculator.Calculate(json);
            var factory = await CreateFactoryAsync(db, new ContentSource(json), ct);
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

                try
                {
                    await ResolveAsync(db, item, options, ct);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    AddConflict(item, exception.Message);
                }
            }

            var relationErrors = await ResolveRelationsAsync(db, items, options, null, ct);
            return new Preparation(items, relationErrors);
        }
    }

    private string? FindCompatibilityError(JsonElement entries)
    {
        var index = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            index++;
            var unexpectedProperties = BaseJsonSeedFactory<TEntity, TDto>.FindUnexpectedProperties(entry);
            if (unexpectedProperties.Count > 0)
            {
                var properties = string.Join(", ", unexpectedProperties.Select(property => $"'{property}'"));
                return $"Seed JSON type mismatch. Entry {index} contains unexpected properties {properties} for the selected {EntityName} type. Select the matching entity type or seed file.";
            }
        }

        return null;
    }

    private PreparedItem ParseItem(
        BaseJsonSeedFactory<TEntity, TDto> factory, JsonElement element, int index, string fingerprint, SeedExecutionOptions options)
    {
        var preview = new SeedImportItem<TDto>(
            $"{fingerprint}:{index.ToString(CultureInfo.InvariantCulture)}", index, element.GetRawText(), null, null,
            SeedImportStatus.Invalid, null, null, [], []);

        try
        {
            var dto = BaseJsonSeedFactory<TEntity, TDto>.DeserializeItem(element)
                ?? throw new InvalidOperationException($"{EntityName} seed entry cannot be null.");
            var effectiveAction = options.ResolveAction(Identity(dto).Action);
            preview = preview with { Input = dto, EffectiveAction = effectiveAction };
            if (!Enum.IsDefined(effectiveAction))
            {
                throw new InvalidOperationException("Unknown effective seed action.");
            }

            var seed = CreateSeedItem(factory, options, dto);
            var identity = Identity(ToDto(seed.Entity));
            if (identity.Name.Length > 150 || identity.NameKey.Length > 150)
            {
                throw new InvalidOperationException($"{EntityName} name and normalized name must not exceed 150 characters.");
            }

            if (seed.Entity.Description.Translations.Any(translation => translation.Content?.Length > 2000))
            {
                throw new InvalidOperationException($"{EntityName} description must not exceed 2000 characters.");
            }

            return new PreparedItem(preview with { Status = SeedImportStatus.Unchanged }, seed);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            return new PreparedItem(preview with { Errors = [exception.Message] }, null);
        }
    }

    private void IdentifyDuplicates(IReadOnlyList<PreparedItem> items, SeedExecutionOptions options)
    {
        var namedItems = items.Where(item => item.Preview.Input is not null && !string.IsNullOrWhiteSpace(Identity(item.Preview.Input).Name));
        var names = namedItems.GroupBy(item => FormatingUtilities.NormalizeNameKey(Identity(item.Preview.Input!).Name));
        foreach (var group in names.Where(group => group.Count() > 1))
        {
            foreach (var item in group)
            {
                AddConflict(item, $"Duplicate {EntityName.ToLowerInvariant()} name key '{group.Key}' in the import.");
            }
        }

        if (!options.IgnoreTopLevelIds)
        {
            var identified = items.Where(item => item.Preview.Input is not null && Identity(item.Preview.Input).Id.HasValue);
            foreach (var group in identified.GroupBy(item => Identity(item.Preview.Input!).Id!.Value).Where(group => group.Count() > 1))
            {
                foreach (var item in group)
                {
                    AddConflict(item, $"Duplicate {EntityName.ToLowerInvariant()} ID '{group.Key}' in the import.");
                }
            }
        }
    }

    private async Task ResolveAsync(PRLabPgDBContext db, PreparedItem item, SeedExecutionOptions options, CancellationToken ct)
    {
        var seed = item.Seed!;
        var existing = await FindExistingAsync(db, seed.Entity, track: false, ct);
        var before = existing is null ? null : Snapshot(existing);
        item.Preview = item.Preview with { Existing = before };

        if (!options.IgnoreTopLevelIds && Identity(item.Preview.Input!).Id is Guid suppliedId)
        {
            if (existing is not null && Identity(ToDto(existing)).Id != suppliedId)
            {
                AddConflict(item, $"The normalized name matches an existing {EntityName.ToLowerInvariant()} with a different ID.");
                return;
            }

            if (existing is null && await IdExistsAsync(db, suppliedId, ct))
            {
                AddConflict(item, $"The supplied ID is already assigned to another or deleted {EntityName.ToLowerInvariant()}.");
                return;
            }
        }

        // Evaluate the existing domain update on a freshly loaded, untracked aggregate.
        var operation = DetermineAndApply(seed, existing, SeedUser);
        var resolved = existing is not null ? Snapshot(existing) :
            operation == SeedImportStatus.Create ? Snapshot(seed.Entity) : null;
        var changes = FindChangedFields(before, resolved, operation);
        if (operation == SeedImportStatus.Update && changes.Contains(nameof(IDescribed.Description)) &&
            await IsSharedDescriptionAsync(db, existing!, ct))
        {
            AddConflict(item, "The description is shared with another entity and cannot be updated independently.");
            return;
        }

        item.Preview = item.Preview with { Status = operation, Resolved = resolved, ChangedFields = changes };
    }

    private static async Task<bool> IsSharedDescriptionAsync(PRLabPgDBContext db, TEntity existing, CancellationToken ct)
    {
        var id = existing.Description.Id;
        var equipment = existing is Equipment currentEquipment
            ? db.Equipments.Where(entity => entity.Id != currentEquipment.Id) : db.Equipments;
        var muscles = existing is Muscle currentMuscle ? db.Muscles.Where(entity => entity.Id != currentMuscle.Id) : db.Muscles;
        var movements = existing is Movement currentMovement ? db.Movements.Where(entity => entity.Id != currentMovement.Id) : db.Movements;
        var exercises = existing is Exercise currentExercise ? db.Exercises.Where(entity => entity.Id != currentExercise.Id) : db.Exercises;
        var categories = existing is MovementCategory currentCategory
            ? db.MovementCategories.Where(entity => entity.Id != currentCategory.Id) : db.MovementCategories;
        var workouts = existing is Workout currentWorkout ? db.Workouts.Where(entity => entity.Id != currentWorkout.Id) : db.Workouts;
        return await equipment.AnyAsync(entity => entity.Description.Id == id, ct)
            || await muscles.AnyAsync(entity => entity.Description.Id == id, ct)
            || await categories.AnyAsync(entity => entity.Description.Id == id, ct)
            || await movements.AnyAsync(entity => entity.Description.Id == id, ct)
            || await exercises.AnyAsync(entity => entity.Description.Id == id, ct)
            || await workouts.AnyAsync(entity => entity.Description.Id == id, ct);
    }

    private SeedImportSnapshot<TDto> Snapshot(TEntity entity) => new(
        ToDto(entity),
        entity.Description.Translations
            .OrderBy(translation => translation.LanguageCode)
            .Select(DescriptionTranslationSeedJsonDto.FromTranslation)
            .ToArray());

    private Guid? SnapshotId(SeedImportSnapshot<TDto>? snapshot) => snapshot is null ? null : Identity(snapshot.Entity).Id;

    private IReadOnlyList<string> FindChangedFields(
        SeedImportSnapshot<TDto>? before, SeedImportSnapshot<TDto>? after, SeedImportStatus operation)
    {
        if (operation != SeedImportStatus.Update || before is null || after is null)
        {
            return [];
        }

        var fields = new List<string>();
        var beforeIdentity = Identity(before.Entity);
        var afterIdentity = Identity(after.Entity);
        if (beforeIdentity.Name != afterIdentity.Name || beforeIdentity.NameKey != afterIdentity.NameKey)
        {
            fields.Add(nameof(Equipment.Name));
        }
        if (!before.Translations.SequenceEqual(after.Translations))
        {
            fields.Add(nameof(IDescribed.Description));
        }

        fields.AddRange(FindEntityChangedFields(before.Entity, after.Entity));
        return fields;
    }

    protected static void AddConflict(PreparedItem item, string error)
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

    private static SeedImportExecutionResult<TDto> Rejected(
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

        return new SeedImportExecutionResult<TDto>(false, items, errors);
    }

    private sealed record ContentSource(string Content) : ISeedJsonSource
    {
        public string ReadJson(EntityType entity) => Content;
    }

    protected sealed class PreparedItem(SeedImportItem<TDto> preview, SeedItem<TEntity>? seed)
    {
        public SeedImportItem<TDto> Preview { get; set; } = preview;
        public SeedItem<TEntity>? Seed { get; } = seed;
    }

    private sealed record Preparation(IReadOnlyList<PreparedItem> Items, IReadOnlyList<string> Errors);
}
