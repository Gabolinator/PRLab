using PRLab.Application.Models.Import;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Utilities;

using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.Import;

/// <summary>Prepares and executes manual seed imports independently of configured seeder history.</summary>
internal abstract class InteractiveEntityImport<TEntity, TDto>(
    DbContextOptions<PRLabPgDBContext> dbOptions,
    ISystemUserProvider userService,
    IAppLogger logger) where TEntity : class, IDescribed where TDto : EntityImportData
{
    protected abstract string EntityName { get; }
    private User? actor;
    private readonly Dictionary<TEntity, Guid?> updateTargets = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<TEntity, VisibilityScope?> visibilityChanges = new(ReferenceEqualityComparer.Instance);
    protected abstract Task<TEntity?> FindByNameAsync(PRLabPgDBContext db, string nameKey, bool track, CancellationToken ct);
    protected abstract Task<TEntity?> FindByIdAsync(PRLabPgDBContext db, Guid id, bool track, CancellationToken ct);
    protected virtual bool MatchByName => true;

    protected Task<TEntity?> ResolveExistingAsync(PRLabPgDBContext db, TEntity entity, bool track, CancellationToken ct) =>
        updateTargets.GetValueOrDefault(entity) is { } targetId
            ? FindByIdAsync(db, targetId, track, ct)
            : MatchByName ? FindByNameAsync(db, Identity(ToDto(entity)).NameKey, track, ct) : Task.FromResult<TEntity?>(null);
    protected abstract BaseJsonImportFactory<TEntity, TDto> CreateFactory();
    protected abstract EntityImportIdentity Identity(TDto dto);
    protected abstract TDto ToDto(TEntity entity);
    protected abstract EntityImportStatus DetermineAndApply(EntityImportCandidate<TEntity> item, TEntity? existing, Func<User> seedUser);
    protected abstract Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<TEntity> item, TEntity? existing, Func<User> seedUser, CancellationToken ct);
    protected abstract IReadOnlyList<string> FindEntityChangedFields(TDto before, TDto after);
    protected virtual Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items, ImportExecutionOptions options, HashSet<string>? selection, CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>([]);
    protected virtual bool MatchesOperation(EntityImportStatus actual, EntityImportItem<TDto> preview) => actual == preview.Status;
    protected virtual Task<ImportExecutionOptions> PrepareOptionsAsync(PRLabPgDBContext db, ImportExecutionOptions options, CancellationToken ct) => Task.FromResult(options);
    protected virtual Task<BaseJsonImportFactory<TEntity, TDto>> CreateFactoryAsync(PRLabPgDBContext db, CancellationToken ct) => Task.FromResult(CreateFactory());
    protected virtual EntityImportSnapshot<TDto>? ExecutionSnapshot(EntityImportItem<TDto> actual, EntityImportItem<TDto> prepared) => prepared.Resolved;
    protected virtual EntityImportCandidate<TEntity> CreateCandidate(BaseJsonImportFactory<TEntity, TDto> factory, ImportExecutionOptions options, TDto dto) => factory.CreateImportCandidate(options, dto);
    protected virtual Task SaveChangesAsync(PRLabPgDBContext db, CancellationToken ct) => db.SaveChangesAsync(ct);
    protected ISystemUserProvider UserService => userService;

    public async Task<EntityImportPreview<TDto>> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct = default)
    {
        try
        {
            return await PreviewAsync(EntityImportJson.Read<TDto>(json), options, ct);
        }
        catch (JsonException exception)
        {
            return new EntityImportPreview<TDto>([], [$"Invalid import JSON: {exception.Message}"]);
        }
    }

    public async Task<EntityImportPreview<TDto>> PreviewAsync(EntityImportDocument<TDto> document, ImportExecutionOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        EntityImportJson.Validate(document);
        await using var db = new PRLabPgDBContext(dbOptions);
        var preparation = await PrepareAsync(db, document, options, ct);
        return new EntityImportPreview<TDto>(preparation.Items.Select(item => item.Preview).ToArray(), preparation.Errors);
    }

    public async Task<EntityImportExecutionResult<TDto>> ExecuteAsync(
        string json, ImportExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default)
    {
        try
        {
            return await ExecuteAsync(EntityImportJson.Read<TDto>(json), options, selectedItemIds, ct);
        }
        catch (JsonException exception)
        {
            return new EntityImportExecutionResult<TDto>(false, [], [$"Invalid import JSON: {exception.Message}"]);
        }
    }

    public async Task<EntityImportExecutionResult<TDto>> ExecuteAsync(EntityImportDocument<TDto> document, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default)
    {
        EntityImportJson.Validate(document);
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
                preparation = await PrepareAsync(db, document, options, ct);

                var errors = ValidateSelection(preparation, selection);
                if (errors.Count > 0)
                {
                    return Rejected(preparation, selection, errors);
                }

                var results = new List<EntityImportItem<TDto>>();
                foreach (var item in preparation.Items)
                {
                    ct.ThrowIfCancellationRequested();
                    if (!selection.Contains(item.Preview.ItemId))
                    {
                        results.Add(item.Preview with { Status = EntityImportStatus.NotSelected });
                        continue;
                    }

                    if (item.Preview.Status == EntityImportStatus.Ignored)
                    {
                        results.Add(item.Preview);
                        continue;
                    }

                    var seed = item.Seed!;
                    var existing = await ResolveExistingAsync(db, seed.Entity, track: true, ct);
                    var before = existing is null ? null : Snapshot(existing);
                    var actual = await ApplyAsync(db, seed, existing, SeedUser, ct);
                    actual = ApplyRequestedVisibility(seed.Entity, existing, actual);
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
                        EntityImportStatus.OutcomeUnknown);
                }
                return new EntityImportExecutionResult<TDto>(true, results, []);
            }, ct);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or RetryLimitExceededException or InvalidOperationException or ArgumentException)
        {
            logger.LogError(GetType().Name, exception.ToString());
            return Rejected(preparation, selection, ["The import could not be saved. The batch was rejected."]);
        }
    }

    protected User SeedUser() => actor ?? userService.GetSystemAdminUser("Seed");

    private async Task<Preparation> PrepareAsync(
        PRLabPgDBContext db, EntityImportDocument<TDto> document, ImportExecutionOptions options, CancellationToken ct)
    {
        actor = options.Actor;
        updateTargets.Clear();
        visibilityChanges.Clear();
        var fingerprint = ContentFingerprintCalculator.Calculate(EntityImportJson.Write(document) +
            string.Join("\n", document.Items.Where(item => item.ParseError is not null).Select(item => item.OriginalJson)));
        var factory = await CreateFactoryAsync(db, ct);
        options = await PrepareOptionsAsync(db, options, ct);
        var items = new List<PreparedItem>();
        foreach (var entry in document.Items)
        {
            ct.ThrowIfCancellationRequested();
            items.Add(await PrepareItemAsync(db, factory, entry, document.Defaults, items.Count, fingerprint,
                options with { SourceName = document.SourceName }, ct));
        }

        IdentifyDuplicates(items);
        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            if (item.Preview.Status is EntityImportStatus.Invalid or EntityImportStatus.Conflict) continue;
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
        var provisionalIds = items.Where(item => item.Preview.Status == EntityImportStatus.Create && item.Preview.Resolved?.Entity.Id is not null)
            .ToDictionary(item => item.Preview.Resolved!.Entity.Id!.Value, item => $"entry:{item.Preview.Index}");
        foreach (var item in items)
        {
            item.Preview = item.Preview with { ItemId = CreateConfirmationId(item.Preview, relationErrors, provisionalIds, options.Actor?.Id.Value) };
        }
        return new Preparation(items, relationErrors);
    }

    private async Task<PreparedItem> PrepareItemAsync(PRLabPgDBContext db, BaseJsonImportFactory<TEntity, TDto> factory,
        EntityImportEntry<TDto> entry, EntityImportDefaults? defaults, int index, string fingerprint, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = new EntityImportItem<TDto>($"{fingerprint}:{index.ToString(CultureInfo.InvariantCulture)}", index,
            entry.OriginalJson ?? JsonSerializer.Serialize(entry), entry.Data, null, EntityImportStatus.Invalid, null, null, [], []);
        if (entry.ParseError is { } parseError) return new PreparedItem(preview with { Errors = [parseError] }, null);
        try
        {
            var operation = options.ResolveAction(entry.Operation ?? defaults?.Operation ?? ImportOperation.Create);
            if (!Enum.IsDefined(operation)) throw new InvalidOperationException("Unknown import operation.");
            if (entry.Data is PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.WorkoutImportJsonDto { CheckForEquivalentContent: true } &&
                (operation is not (ImportOperation.Create or ImportOperation.Update) ||
                 operation == ImportOperation.Update && entry.UpdateTargetId is null ||
                 operation == ImportOperation.Create && entry.UpdateTargetId is not null))
                throw new InvalidOperationException("Analyzed workouts require Create or an explicit Update target.");
            if (operation == ImportOperation.Update && entry.UpdateTargetId is null)
                throw new InvalidOperationException("An update requires an explicit destination target.");
            if (operation == ImportOperation.Create && entry.UpdateTargetId is not null)
                throw new InvalidOperationException("A create cannot specify an update target.");
            var isMuscle = IsMuscleEntity();
            var existing = entry.UpdateTargetId is { } targetId
                ? await FindByIdAsync(db, targetId, false, ct)
                : MatchByName && operation != ImportOperation.Create
                    ? await FindByNameAsync(db, FormatingUtilities.NormalizeNameKey(entry.Data.Name), false, ct)
                    : null;
            if (entry.UpdateTargetId is not null && existing is null)
                return new PreparedItem(preview with { EffectiveAction = operation, Status = EntityImportStatus.Conflict,
                    Errors = ["The explicit update target does not exist."] }, null);
            if (existing is not null && MatchByName)
            {
                var nameMatch = await FindByNameAsync(db, FormatingUtilities.NormalizeNameKey(entry.Data.Name), false, ct);
                if (nameMatch is not null && Identity(ToDto(nameMatch)).Id != Identity(ToDto(existing)).Id)
                    throw new InvalidOperationException("The supplied name belongs to another destination entity.");
            }
            if (isMuscle && (entry.Creation?.OwnerUserId is not null || entry.UpdateVisibility is not null ||
                entry.Creation?.Origin is not (null or DataOrigin.BuiltIn)))
                throw new InvalidOperationException("Muscles are built-in and have no configurable owner or visibility.");
            var origin = isMuscle ? DataOrigin.BuiltIn : entry.Creation?.Origin ?? defaults?.Creation?.Origin ?? DataOrigin.Imported;
            var ownerId = entry.Creation?.OwnerUserId ?? (origin == DataOrigin.BuiltIn ? null : defaults?.Creation?.OwnerUserId);
            VisibilityScope? visibility = isMuscle ? null : entry.Creation?.VisibilityScope ??
                (entry.Creation?.Origin == DataOrigin.BuiltIn ? VisibilityScope.Public : defaults?.Creation?.VisibilityScope) ??
                (origin == DataOrigin.BuiltIn ? VisibilityScope.Public : VisibilityScope.Private);
            if (existing is IOwnedData owned)
            {
                origin = owned.Ownership.Origin;
                ownerId = owned.Ownership.OwnerUserId?.Value;
                visibility = entry.UpdateVisibility ?? (existing as IVisibilityScoped)?.Visibility.Scope;
            }
            User? owner = null;
            if (origin != DataOrigin.BuiltIn)
            {
                var id = ownerId is { } requested ? UserId.FromGuid(requested) : SeedUser().Id;
                owner = await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id && !user.Audit.IsDeleted, ct)
                    ?? throw new InvalidOperationException("The destination owner does not exist or has been deleted.");
            }
            else if (ownerId is not null) throw new InvalidOperationException("Built-in entities cannot have an owner.");
            DataAccessPolicy.ValidateOwnership(origin, owner?.Id);
            DataAccessPolicy.ValidateVisibility(origin, visibility);
            var dto = (TDto)(entry.Data with { Id = null, Origin = origin, OwnerUserId = owner?.Id.Value, VisibilityScope = visibility, Action = operation });
            if (dto is PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.WorkoutImportJsonDto workoutDto && existing is Workout existingWorkout)
                dto = (TDto)(EntityImportData)(workoutDto with { Provenance = ((PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.WorkoutImportJsonDto)(object)ToDto(existing)).Provenance });
            preview = preview with { Input = dto, EffectiveAction = operation };
            _ = Identity(dto);
            if (existing is null && entry.Source?.OwnerUserId is { } sourceOwner && sourceOwner != owner?.Id.Value)
                preview = preview with { Warnings = ["Source ownership differs from the configured destination ownership."] };
            var effectiveOptions = options with { DestinationOwner = owner, SourceFingerprint = EntityImportJson.CalculateSourceFingerprint(entry.Data),
                IgnoreTopLevelIds = options.IgnoreTopLevelIds || existing is null };
            var seed = CreateCandidate(factory, effectiveOptions, dto);
            updateTargets[seed.Entity] = entry.UpdateTargetId;
            visibilityChanges[seed.Entity] = entry.UpdateVisibility;
            var identity = Identity(ToDto(seed.Entity));
            if (identity.Name.Length > 150 || identity.NameKey.Length > 150)
                throw new InvalidOperationException($"{EntityName} name and normalized name must not exceed 150 characters.");
            if (seed.Entity.Description.Translations.Any(translation => translation.Content?.Length > 2000))
                throw new InvalidOperationException($"{EntityName} description must not exceed 2000 characters.");
            return new PreparedItem(preview with { Status = EntityImportStatus.Unchanged }, seed);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            return new PreparedItem(preview with { Errors = [exception.Message] }, null);
        }
    }

    private EntityImportStatus ApplyRequestedVisibility(TEntity candidate, TEntity? existing, EntityImportStatus status)
    {
        if (status is not (EntityImportStatus.Update or EntityImportStatus.Unchanged) ||
            existing is not IVisibilityScoped visible || existing is not IOwnedData owned ||
            visibilityChanges.GetValueOrDefault(candidate) is not { } scope)
            return status;
        var visibility = VisibilityInfo.FromPreferenceOrDefault(owned.Ownership, scope);
        return visible.UpdateVisibility(visibility, SeedUser()) ? EntityImportStatus.Update : status;
    }

    private static string CreateConfirmationId(EntityImportItem<TDto> item, IReadOnlyList<string> relationErrors, IReadOnlyDictionary<Guid, string> provisionalIds, Guid? actorId)
    {
        var resolved = JsonSerializer.SerializeToNode(item.Resolved);
        if (resolved?["Entity"] is JsonObject entity)
        {
            // Retain confirmed persisted identities; independently generated identities can vary between preparations.
            var stableIds = new HashSet<Guid>();
            if (item.Existing is not null)
            {
                foreach (var node in StructuralNodes(JsonSerializer.SerializeToNode(item.Existing.Entity)))
                    if (Guid.TryParse(node["Id"]?.ToString(), out var id)) stableIds.Add(id);
                foreach (var node in StructuralNodes(JsonSerializer.SerializeToNode(item.Input)))
                    if (Guid.TryParse(node["Id"]?.ToString(), out var id)) stableIds.Add(id);
            }
            foreach (var node in StructuralNodes(entity))
                if (!Guid.TryParse(node["Id"]?.ToString(), out var id) || !stableIds.Contains(id)) node.Remove("Id");
            if (item.Input is PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.WorkoutImportJsonDto { Provenance: null } &&
                entity["Provenance"] is JsonObject provenance)
            {
                provenance.Remove("ImportedAt");
            }
        }
        NormalizeProvisionalReferences(resolved, provisionalIds);
        var confirmed = JsonSerializer.Serialize(new
        {
            item.ItemId, ActorId = actorId, item.Input, item.EffectiveAction, item.Status, item.Existing,
            Resolved = resolved, item.ChangedFields, item.Errors, item.Warnings, RelationErrors = relationErrors
        });
        return $"{item.ItemId}:{ContentFingerprintCalculator.Calculate(confirmed)}";
    }

    private static void NormalizeProvisionalReferences(JsonNode? node, IReadOnlyDictionary<Guid, string> provisionalIds)
    {
        if (node is JsonObject obj)
        {
            foreach (var property in obj.ToArray())
            {
                if (property.Value is JsonValue value && value.TryGetValue<string>(out var text) &&
                    Guid.TryParse(text, out var id) && provisionalIds.TryGetValue(id, out var replacement))
                    obj[property.Key] = replacement;
                else NormalizeProvisionalReferences(property.Value, provisionalIds);
            }
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array) NormalizeProvisionalReferences(child, provisionalIds);
        }
    }

    private static IEnumerable<JsonObject> StructuralNodes(JsonNode? root)
    {
        if (root is not JsonObject entity) yield break;
        yield return entity;
        if (entity["Steps"] is JsonArray steps)
            foreach (var step in steps.OfType<JsonObject>()) yield return step;
        if (entity["Blocks"] is not JsonArray assignments) yield break;
        foreach (var assignment in assignments.OfType<JsonObject>())
        {
            yield return assignment;
            if (assignment["Block"] is not JsonObject block) continue;
            yield return block;
            if (block["Segments"] is not JsonArray segments) continue;
            foreach (var segment in segments.OfType<JsonObject>())
            {
                yield return segment;
                if (segment["Steps"] is JsonArray segmentSteps)
                    foreach (var step in segmentSteps.OfType<JsonObject>()) yield return step;
            }
        }
    }

    private static bool IsMuscleEntity() => EntityImportJson.EntityTypeFor<TDto>() == EntityType.Muscle;

    private void IdentifyDuplicates(IReadOnlyList<PreparedItem> items)
    {
        var namedItems = items.Where(item => !string.IsNullOrWhiteSpace(item.Preview.Input?.Name));
        var names = namedItems.GroupBy(item => FormatingUtilities.NormalizeNameKey(item.Preview.Input!.Name));
        foreach (var group in names.Where(group => MatchByName && group.Count() > 1))
        {
            foreach (var item in group)
                AddConflict(item, $"Duplicate {EntityName.ToLowerInvariant()} name key '{group.Key}' in the import.");
        }

        var targeted = items.Where(item => item.Seed is not null && updateTargets.GetValueOrDefault(item.Seed.Entity).HasValue);
        foreach (var group in targeted.GroupBy(item => updateTargets[item.Seed!.Entity]).Where(group => group.Count() > 1))
        {
            foreach (var item in group)
                AddConflict(item, $"Multiple entries target the same destination {EntityName.ToLowerInvariant()} '{group.Key}'.");
        }
    }

    private async Task ResolveAsync(PRLabPgDBContext db, PreparedItem item, ImportExecutionOptions options, CancellationToken ct)
    {
        var seed = item.Seed!;
        var existing = await ResolveExistingAsync(db, seed.Entity, track: false, ct);
        var before = existing is null ? null : Snapshot(existing);
        item.Preview = item.Preview with { Existing = before };

        var target = updateTargets.GetValueOrDefault(seed.Entity);
        if (target is not null && existing is null)
        {
            AddConflict(item, "The specified update target no longer exists.");
            return;
        }
        if (seed.Action == ImportOperation.Create && existing is not null)
        {
            AddConflict(item, "An entity with this normalized name already exists.");
            return;
        }
        if (seed.Action == ImportOperation.Update && existing is null)
        {
            AddConflict(item, "The update target could not be resolved.");
            return;
        }

        // Evaluate the existing domain update on a freshly loaded, untracked aggregate.
        var operation = DetermineAndApply(seed, existing, SeedUser);
        operation = ApplyRequestedVisibility(seed.Entity, existing, operation);
        var resolved = existing is not null ? Snapshot(existing) :
            operation == EntityImportStatus.Create ? Snapshot(seed.Entity) : null;
        var changes = FindChangedFields(before, resolved, operation);
        if (operation == EntityImportStatus.Update && changes.Contains(nameof(IDescribed.Description)) &&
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

    private EntityImportSnapshot<TDto> Snapshot(TEntity entity) => new(
        ToDto(entity),
        entity.Description.Translations
            .OrderBy(translation => translation.LanguageCode)
            .Select(DescriptionTranslationImportJsonDto.FromTranslation)
            .ToArray());

    private Guid? SnapshotId(EntityImportSnapshot<TDto>? snapshot) => snapshot is null ? null : Identity(snapshot.Entity).Id;

    private IReadOnlyList<string> FindChangedFields(
        EntityImportSnapshot<TDto>? before, EntityImportSnapshot<TDto>? after, EntityImportStatus operation)
    {
        if (operation != EntityImportStatus.Update || before is null || after is null)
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

        if (before.Entity.VisibilityScope != after.Entity.VisibilityScope) fields.Add(nameof(EntityImportData.VisibilityScope));
        fields.AddRange(FindEntityChangedFields(before.Entity, after.Entity));
        return fields;
    }

    protected static void AddConflict(PreparedItem item, string error)
    {
        var status = item.Preview.Status == EntityImportStatus.Invalid ? EntityImportStatus.Invalid : EntityImportStatus.Conflict;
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
            errors.Add("The confirmed import preview changed. Preview the current import and confirm again.");
        }

        if (preparation.Items.Any(item => selection.Contains(item.Preview.ItemId) &&
            item.Preview.Status is EntityImportStatus.Invalid or EntityImportStatus.Conflict))
        {
            errors.Add("The selection contains invalid or conflicting entries.");
        }

        return errors;
    }

    private static EntityImportExecutionResult<TDto> Rejected(
        Preparation? preparation, HashSet<string> selection, IReadOnlyList<string> errors,
        EntityImportStatus uncommittedStatus = EntityImportStatus.NotExecuted)
    {
        var items = preparation?.Items.Select(item => item.Preview with
        {
            Status = !selection.Any(selected => SameEntry(selected, item.Preview.ItemId))
                ? EntityImportStatus.NotSelected
                : item.Preview.Status is EntityImportStatus.Invalid or EntityImportStatus.Conflict or EntityImportStatus.Ignored
                    ? item.Preview.Status
                    : selection.Contains(item.Preview.ItemId) ? uncommittedStatus : EntityImportStatus.Conflict
        }).ToArray() ?? [];

        return new EntityImportExecutionResult<TDto>(false, items, errors);
    }

    private static bool SameEntry(string previous, string current) =>
        previous[..Math.Max(0, previous.LastIndexOf(':'))] == current[..Math.Max(0, current.LastIndexOf(':'))];


    protected sealed class PreparedItem(EntityImportItem<TDto> preview, EntityImportCandidate<TEntity>? seed)
    {
        public EntityImportItem<TDto> Preview { get; set; } = preview;
        public EntityImportCandidate<TEntity>? Seed { get; } = seed;
    }

    private sealed record Preparation(IReadOnlyList<PreparedItem> Items, IReadOnlyList<string> Errors);
}
