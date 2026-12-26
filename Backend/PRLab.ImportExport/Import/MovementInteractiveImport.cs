using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Movement;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.Import;

public sealed class MovementInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public Task<SeedImportPreview<MovementSeedJsonDto>> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default) =>
        new MovementImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<SeedImportExecutionResult<MovementSeedJsonDto>> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new MovementImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    private sealed class MovementImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveSeedImport<Movement, MovementSeedJsonDto>(dbOptions, userService, logger)
    {
        private MovementSeedCatalogs catalogs = null!;

        protected override string EntityName => "Movement";
        protected override BaseJsonSeedFactory<Movement, MovementSeedJsonDto> CreateFactory(ISeedJsonSource source) =>
            new JsonMovementSeedFactory(UserService, source, new MovementSeedRelationResolver(), catalogs);

        protected override async Task<BaseJsonSeedFactory<Movement, MovementSeedJsonDto>> CreateFactoryAsync(PRLabPgDBContext db, ISeedJsonSource source, CancellationToken ct)
        {
            catalogs = new MovementSeedCatalogs(
                await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct),
                await SeedCatalogBuilder.CreateMuscleCatalog(db, ct),
                await SeedCatalogBuilder.CreateMovementCategoryCatalog(db, ct, track: true),
                await SeedCatalogBuilder.CreateMovementCatalog(db, ct));
            return CreateFactory(source);
        }

        protected override SeedImportIdentity Identity(MovementSeedJsonDto dto)
        {
            ValidateCollections(dto);
            return new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        }

        protected override MovementSeedJsonDto ToDto(Movement entity) => MovementSeedJsonDto.FromMovement(entity, catalogs);
        protected override Task<Movement?> FindExistingAsync(PRLabPgDBContext db, Movement entity, bool track, CancellationToken ct) =>
            MovementSeedUpsert.FindExistingAsync(db, entity, track, ct);
        protected override Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct) =>
            db.Movements.AnyAsync(entity => entity.Id == MovementId.FromGuid(id), ct);
        protected override SeedImportStatus DetermineAndApply(SeedItem<Movement> item, Movement? existing, Func<User> seedUser) =>
            MovementSeedUpsert.DetermineAndApply(item, existing, seedUser);
        protected override Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<Movement> item, Movement? existing, Func<User> seedUser, CancellationToken ct) =>
            MovementSeedUpsert.ApplyAsync(db, item, existing, seedUser, ct);
        protected override bool MatchesOperation(SeedImportStatus actual, SeedImportItem<MovementSeedJsonDto> preview) =>
            base.MatchesOperation(actual, preview) || actual == SeedImportStatus.Unchanged && preview.ChangedFields.Contains(nameof(Movement.VariantOf));

        protected override IReadOnlyList<string> FindEntityChangedFields(MovementSeedJsonDto before, MovementSeedJsonDto after)
        {
            var previous = JsonSerializer.SerializeToElement(before);
            var current = JsonSerializer.SerializeToElement(after);
            return previous.EnumerateObject()
                .Where(property => property.Name is not ("Id" or "Name" or "NameKey" or "Description" or "Action"))
                .Where(property => property.Value.GetRawText() != current.GetProperty(property.Name).GetRawText())
                .Select(property => property.Name)
                .ToArray();
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items,
            SeedExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            if (selection is null)
            {
                await ValidatePositionChangesAsync(db, items, ct);
            }

            var activeItems = items.Where(item => CanApply(item) && (selection is null || selection.Contains(item.Preview.ItemId))).ToArray();
            var availableMovements = BuildMovementCatalog(items, selection);
            var parents = availableMovements.GetAll().ToDictionary(entity => entity.Id, entity => entity.VariantOfId);
            var plannedParents = new Dictionary<PreparedItem, Movement?>();
            var errors = new List<string>();
            foreach (var item in activeItems)
            {
                try
                {
                    var parent = item.Preview.Input!.VariantOf is { } reference
                        ? JsonMovementSeedFactory.ResolveMovementReference(options, reference, availableMovements) : null;
                    plannedParents[item] = parent;
                    parents[MovementId.FromGuid(item.Preview.Resolved!.Entity.Id!.Value)] = parent?.Id;
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    ReportConflict(item, $"VariantOf: {exception.Message} A new parent movement must be valid and selected.", selection, errors);
                }
            }

            foreach (var (item, parent) in plannedParents)
            {
                try
                {
                    var sourceId = MovementId.FromGuid(item.Preview.Resolved!.Entity.Id!.Value);
                    JsonMovementSeedFactory.ValidateVariantRelationships(parents, [sourceId]);
                    if (selection is not null)
                    {
                        var source = db.Movements.Local.SingleOrDefault(entity => entity.Id == sourceId)
                            ?? await db.Movements.ForFullWrite().SingleAsync(entity => entity.Id == sourceId, ct);
                        if (source.VariantOfId != parent?.Id)
                        {
                            if (parent is null)
                            {
                                source.RemoveVariantParent(UserService.GetSystemAdminUser("Seed"));
                            }
                            else
                            {
                                source.MakeVariantOf(parent.Id, UserService.GetSystemAdminUser("Seed"));
                            }
                        }
                    }
                    SetResolvedParent(item, parent);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    ReportConflict(item, exception.Message, selection, errors);
                }
            }
            if (selection is null)
            {
                PropagateInvalidParents(items, plannedParents);
            }
            return errors;
        }

        private static bool CanApply(PreparedItem item) =>
            item.Preview.Resolved is not null && item.Preview.Status is SeedImportStatus.Create or SeedImportStatus.Update or SeedImportStatus.Unchanged;

        private static void PropagateInvalidParents(IReadOnlyList<PreparedItem> items, IReadOnlyDictionary<PreparedItem, Movement?> plannedParents)
        {
            bool changed;
            do
            {
                changed = false;
                var invalidNewIds = items
                    .Where(item => item.Preview.Existing is null && item.Preview.Status == SeedImportStatus.Conflict && item.Seed is not null)
                    .Select(item => item.Seed!.Entity.Id)
                    .ToHashSet();
                foreach (var (item, parent) in plannedParents.Where(plan => CanApply(plan.Key)))
                {
                    if (parent is not null && invalidNewIds.Contains(parent.Id))
                    {
                        AddConflict(item, $"VariantOf parent '{parent.Name}' cannot be created because its import entry has conflicts.");
                        changed = true;
                    }
                }
            } while (changed);
        }

        private static void ValidateCollections(MovementSeedJsonDto dto)
        {
            if (dto.Category is null || dto.AllowedWorkTargetTypes is null || dto.EquipmentRequirements is null || dto.Muscles is null ||
                dto.Patterns is null || dto.ExecutionPositions is null || dto.DefaultExecutionPositions is null ||
                dto.EquipmentRequirements.Any(requirement => requirement is null || requirement.Options is null || requirement.Options.Any(option => option is null)) ||
                dto.Muscles.Any(muscle => muscle is null) || dto.ExecutionPositions.Any(position => position is null) ||
                dto.DefaultExecutionPositions.Any(position => position is null))
            {
                throw new ArgumentException("Movement relationships and required collections must contain valid entries, not null values.");
            }
        }

        private static void ReportConflict(PreparedItem item, string error, HashSet<string>? selection, List<string> errors)
        {
            if (selection is null)
            {
                AddConflict(item, error);
            }
            else
            {
                errors.Add($"{item.Preview.Input!.Name}: {error}");
            }
        }

        private static void SetResolvedParent(PreparedItem item, Movement? parent)
        {
            var snapshot = item.Preview.Resolved!;
            var reference = parent is null ? null : SeedEntityReferenceJsonDto.FromMovement(parent);
            var changed = item.Preview.Existing?.Entity.VariantOf?.Id != reference?.Id;
            item.Preview = item.Preview with
            {
                Resolved = snapshot with { Entity = snapshot.Entity with { VariantOf = reference } },
                Status = changed && item.Preview.Status == SeedImportStatus.Unchanged ? SeedImportStatus.Update : item.Preview.Status,
                ChangedFields = changed && item.Preview.Existing is not null
                    ? item.Preview.ChangedFields.Concat([nameof(Movement.VariantOf)]).Distinct().ToArray() : item.Preview.ChangedFields
            };
        }

        private MovementSeedCatalog BuildMovementCatalog(IReadOnlyList<PreparedItem> items, HashSet<string>? selection)
        {
            var movements = catalogs.Movement!.GetAll().ToList();
            foreach (var item in items.Where(item => CanApply(item) && item.Preview.Existing is null &&
                (selection is null || selection.Contains(item.Preview.ItemId))))
            {
                movements.Add(item.Seed!.Entity);
            }
            return new MovementSeedCatalog(new EntityCatalog<MovementId, Movement>(movements, entity => entity.Id, entity => entity.NameKey));
        }

        private async Task ValidatePositionChangesAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items, CancellationToken ct)
        {
            var eligible = items.Where(CanApply).ToArray();
            var positions = eligible.SelectMany(item => item.Seed!.Entity.ExecutionPositions.Select(position => (Item: item, Position: position))).ToArray();
            foreach (var duplicates in positions.GroupBy(value => value.Position.Id).Where(group => group.Count() > 1))
            {
                foreach (var entry in duplicates)
                {
                    AddConflict(entry.Item, $"Execution position ID '{entry.Position.Id}' is used by multiple import entries.");
                }
            }

            var ids = positions.Select(value => value.Position.Id).ToArray();
            var existingPositions = await db.Set<MovementExecutionPosition>().AsNoTracking().Where(position => ids.Contains(position.Id)).ToArrayAsync(ct);
            foreach (var item in eligible.Where(CanApply))
            {
                var movementId = MovementId.FromGuid(item.Preview.Resolved!.Entity.Id!.Value);
                if (existingPositions.Any(position => position.MovementId != movementId && item.Seed!.Entity.ExecutionPositions.Any(candidate => candidate.Id == position.Id)))
                {
                    AddConflict(item, "An execution position ID belongs to another movement.");
                    continue;
                }
                if (item.Preview.Existing is null)
                {
                    continue;
                }
                try
                {
                    // Run the existing reference guards against a tracked aggregate without saving preview changes.
                    await using var validationDb = new PRLabPgDBContext(dbOptions);
                    var existing = await MovementSeedUpsert.FindExistingAsync(validationDb, item.Seed!.Entity, true, ct);
                    MovementSeedUpsert.DetermineAndApply(item.Seed, existing, () => UserService.GetSystemAdminUser("Seed"));
                    await MovementSeedUpsert.ValidateReferencesAsync(validationDb, existing!, ct);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    AddConflict(item, exception.Message);
                }
            }
        }
    }
}
