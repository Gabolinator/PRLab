using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Muscle;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Infrastructure.DB.Query;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.Import;

public sealed class MuscleInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public Task<EntityImportPreview<MuscleImportJsonDto>> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct = default) =>
        new MuscleImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<EntityImportExecutionResult<MuscleImportJsonDto>> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new MuscleImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    public Task<EntityImportPreview<MuscleImportJsonDto>> PreviewAsync(EntityImportDocument<MuscleImportJsonDto> document, ImportExecutionOptions options, CancellationToken ct = default) =>
        new MuscleImportPipeline(dbOptions, userService, logger).PreviewAsync(document, options, ct);

    public Task<EntityImportExecutionResult<MuscleImportJsonDto>> ExecuteAsync(EntityImportDocument<MuscleImportJsonDto> document, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new MuscleImportPipeline(dbOptions, userService, logger).ExecuteAsync(document, options, selectedItemIds, ct);

    private sealed class MuscleImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveEntityImport<Muscle, MuscleImportJsonDto>(dbOptions, userService, logger)
    {
        protected override string EntityName => "Muscle";
        protected override BaseJsonImportFactory<Muscle, MuscleImportJsonDto> CreateFactory() => new JsonMuscleImportFactory(UserService, null, new MuscleAntagonistImportRelationResolver());
        protected override EntityImportIdentity Identity(MuscleImportJsonDto dto)
        {
            if (dto.Antagonists is null || dto.Antagonists.Any(reference => reference is null))
            {
                throw new ArgumentException("Antagonists must be an array of muscle references.");
            }
            return new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        }

        protected override bool MatchesOperation(EntityImportStatus actual, EntityImportItem<MuscleImportJsonDto> preview) =>
            base.MatchesOperation(actual, preview) || (actual == EntityImportStatus.Unchanged && preview.ChangedFields.Contains("Antagonists"));

        protected override MuscleImportJsonDto ToDto(Muscle entity) => MuscleImportJsonDto.FromMuscle(entity);

        protected override Task<Muscle?> FindByNameAsync(PRLabPgDBContext db, string nameKey, bool track, CancellationToken ct) =>
            (track ? db.Muscles.ForFullWrite() : db.Muscles.ForFullRead()).WithAliases().SingleOrDefaultAsync(entity => entity.NameKey == nameKey, ct);
        protected override Task<Muscle?> FindByIdAsync(PRLabPgDBContext db, Guid id, bool track, CancellationToken ct) =>
            (track ? db.Muscles.ForFullWrite() : db.Muscles.ForFullRead()).WithAliases().SingleOrDefaultAsync(entity => entity.Id == MuscleId.FromGuid(id), ct);
        protected override EntityImportStatus DetermineAndApply(EntityImportCandidate<Muscle> item, Muscle? existing, Func<User> seedUser) =>
            MuscleImportUpsert.DetermineAndApply(item, existing, seedUser);
        protected override Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<Muscle> item, Muscle? existing, Func<User> seedUser, CancellationToken ct) =>
            MuscleImportUpsert.ApplyAsync(db, item, existing, seedUser, ct);

        protected override IReadOnlyList<string> FindEntityChangedFields(MuscleImportJsonDto before, MuscleImportJsonDto after)
        {
            var fields = new List<string>();
            if (before.LatinName != after.LatinName) fields.Add("LatinName");
            if (before.BodySection != after.BodySection) fields.Add("BodySection");
            if (!(before.Aliases ?? []).SequenceEqual(after.Aliases ?? [])) fields.Add("Aliases");
            if (!before.Functions.SequenceEqual(after.Functions)) fields.Add("Functions");
            return fields;
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items, ImportExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            var catalog = await (selection is null ? db.Muscles.ForFullRead() : db.Muscles.ForFullWrite()).WithAliases().ToListAsync(ct);
            var entities = new Dictionary<string, Muscle>();
            foreach (var item in items.Where(item => item.Preview.Resolved is not null))
            {
                var resolved = item.Preview.Resolved!.Entity;
                var entity = catalog.FirstOrDefault(entity => entity.Id.Value == resolved.Id) ?? item.Seed!.Entity;
                if (selection is null && entity.Name != resolved.Name) entity.Rename(resolved.Name, SeedUser());
                entities[item.Preview.ItemId] = entity;
                if (!catalog.Any(value => value.Id == entity.Id)) catalog.Add(entity);
            }
            var errors = new List<string>();
            foreach (var item in items.Where(item => item.Preview.Resolved is not null && (selection is null || selection.Contains(item.Preview.ItemId))))
            {
                var source = entities[item.Preview.ItemId];
                foreach (var reference in item.Preview.Input!.Antagonists)
                {
                    var target = ResolveReference(catalog, reference, options, out var resolutionError);
                    if (target is null || target.Id == source.Id)
                    {
                        errors.Add($"{source.Name}: {resolutionError ?? $"unresolved or self antagonist reference '{reference.Name ?? reference.NameKey ?? reference.Id.ToString()}'."}");
                        continue;
                    }
                    var sourceMissing = !source.Antagonists.Any(value => value.AntagonistMuscleId == target.Id);
                    var targetMissing = !target.Antagonists.Any(value => value.AntagonistMuscleId == source.Id);
                    var targetItem = items.FirstOrDefault(value => entities.GetValueOrDefault(value.Preview.ItemId)?.Id == target.Id);
                    if (targetMissing && (targetItem is null || targetItem.Preview.Resolved is null || (selection is not null && !selection.Contains(targetItem.Preview.ItemId))))
                    {
                        errors.Add($"{source.Name}: select antagonist '{target.Name}' as well; the pair would modify an unselected muscle.");
                        continue;
                    }
                    if (selection is not null && targetItem?.Preview.Status == EntityImportStatus.Create && !selection.Contains(targetItem.Preview.ItemId))
                    {
                        errors.Add($"{source.Name}: antagonist '{target.Name}' was not selected.");
                        continue;
                    }
                    if (selection is not null)
                    {
                        source.AddAntagonist(target.Id);
                        target.AddAntagonist(source.Id);
                    }
                    AddResolvedReference(item, target);
                    if (targetItem is not null) AddResolvedReference(targetItem, source);
                    foreach (var changedItem in new[] { sourceMissing ? item : null, targetMissing ? targetItem : null }.OfType<PreparedItem>())
                    {
                        changedItem.Preview = changedItem.Preview with
                        {
                            Status = changedItem.Preview.Status == EntityImportStatus.Unchanged ? EntityImportStatus.Update : changedItem.Preview.Status,
                            ChangedFields = changedItem.Preview.ChangedFields.Concat(["Antagonists"]).Distinct().ToArray()
                        };
                    }
                }
            }
            if (selection is null && errors.Count > 0)
            {
                foreach (var item in items)
                {
                    var itemErrors = errors.Where(error => error.StartsWith((entities.GetValueOrDefault(item.Preview.ItemId)?.Name ?? "\0") + ":", StringComparison.Ordinal)).ToArray();
                    if (itemErrors.Length > 0) item.Preview = item.Preview with { Status = EntityImportStatus.Conflict, Errors = itemErrors };
                }
                return [];
            }
            return errors;
        }
        private static Muscle? ResolveReference(IReadOnlyList<Muscle> catalog, EntityReferenceJsonDto reference, ImportExecutionOptions options, out string? error)
        {
            try
            {
                var references = new PRLab.Application.Models.DB.Seeding.Catalog.MuscleSeedCatalog(
                    new PRLab.Domain.Model.Catalog.EntityCatalog<MuscleId, Muscle>(catalog, entity => entity.Id, entity => entity.NameKey));
                error = null;
                return references.ResolveReference(reference.Id is { } id ? MuscleId.FromGuid(id) : null,
                    reference.NameKey, reference.Name, options.IgnoreReferenceIds);
            }
            catch (InvalidOperationException exception)
            {
                error = exception.Message;
                return null;
            }
        }

        private static void AddResolvedReference(PreparedItem item, Muscle target)
        {
            var snapshot = item.Preview.Resolved!;
            if (snapshot.Entity.Antagonists.Any(reference => reference.Id == target.Id.Value)) return;
            item.Preview = item.Preview with { Resolved = snapshot with { Entity = snapshot.Entity with
            {
                Antagonists = [..snapshot.Entity.Antagonists, new EntityReferenceJsonDto { Id = target.Id.Value, Name = target.Name, NameKey = target.NameKey }]
            } } };
        }
    }
}
