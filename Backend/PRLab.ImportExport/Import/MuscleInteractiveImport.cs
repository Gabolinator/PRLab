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
    private readonly MuscleImportPipeline pipeline = new(dbOptions, userService, logger);

    public Task<SeedImportPreview<MuscleSeedJsonDto>> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default) =>
        pipeline.PreviewAsync(json, options, ct);

    public Task<SeedImportExecutionResult<MuscleSeedJsonDto>> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        pipeline.ExecuteAsync(json, options, selectedItemIds, ct);

    private sealed class MuscleImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveSeedImport<Muscle, MuscleSeedJsonDto>(dbOptions, userService, logger)
    {
        protected override string EntityName => "Muscle";
        protected override BaseJsonSeedFactory<Muscle, MuscleSeedJsonDto> CreateFactory(ISeedJsonSource source) => new JsonMuscleSeedFactory(UserService, source, new MuscleAntagonistSeedRelationResolver());
        protected override SeedImportIdentity Identity(MuscleSeedJsonDto dto)
        {
            if (dto.Antagonists is null || dto.Antagonists.Any(reference => reference is null))
            {
                throw new ArgumentException("Antagonists must be an array of muscle references.");
            }
            return new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        }

        protected override bool MatchesOperation(SeedImportStatus actual, SeedImportItem<MuscleSeedJsonDto> preview) =>
            base.MatchesOperation(actual, preview) || (actual == SeedImportStatus.Unchanged && preview.ChangedFields.Contains("Antagonists"));

        protected override MuscleSeedJsonDto ToDto(Muscle entity) => MuscleSeedJsonDto.FromMuscle(entity);

        protected override Task<Muscle?> FindExistingAsync(PRLabPgDBContext db, Muscle entity, bool track, CancellationToken ct) =>
            MuscleSeedUpsert.FindExistingAsync(db, entity, track, ct);
        protected override Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct) =>
            db.Muscles.AnyAsync(entity => entity.Id == MuscleId.FromGuid(id), ct);
        protected override SeedImportStatus DetermineAndApply(SeedItem<Muscle> item, Muscle? existing, Func<User> seedUser) =>
            MuscleSeedUpsert.DetermineAndApply(item, existing, seedUser);
        protected override Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<Muscle> item, Muscle? existing, Func<User> seedUser, CancellationToken ct) =>
            MuscleSeedUpsert.ApplyAsync(db, item, existing, seedUser, ct);

        protected override IReadOnlyList<string> FindEntityChangedFields(MuscleSeedJsonDto before, MuscleSeedJsonDto after)
        {
            var fields = new List<string>();
            if (before.LatinName != after.LatinName) fields.Add("LatinName");
            if (before.BodySection != after.BodySection) fields.Add("BodySection");
            if (!(before.Aliases ?? []).SequenceEqual(after.Aliases ?? [])) fields.Add("Aliases");
            if (!before.Functions.SequenceEqual(after.Functions)) fields.Add("Functions");
            return fields;
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items, SeedExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            var catalog = await db.Muscles.ForFullWrite().WithAliases().ToListAsync(ct);
            var entities = new Dictionary<string, Muscle>();
            foreach (var item in items.Where(item => item.Preview.Resolved is not null))
            {
                var resolved = item.Preview.Resolved!.Entity;
                var entity = catalog.FirstOrDefault(entity => entity.NameKey == resolved.NameKey) ?? item.Seed!.Entity;
                entities[item.Preview.ItemId] = entity;
                if (!catalog.Any(value => value.Id == entity.Id)) catalog.Add(entity);
            }
            var errors = new List<string>();
            foreach (var item in items.Where(item => item.Preview.Resolved is not null && (selection is null || selection.Contains(item.Preview.ItemId))))
            {
                var source = entities[item.Preview.ItemId];
                foreach (var reference in item.Preview.Input!.Antagonists)
                {
                    var target = ResolveReference(catalog, reference, options);
                    if (target is null || target.Id == source.Id)
                    {
                        errors.Add($"{source.Name}: unresolved or self antagonist reference '{reference.Name ?? reference.NameKey ?? reference.Id.ToString()}'.");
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
                    if (selection is not null && targetItem?.Preview.Status == SeedImportStatus.Create && !selection.Contains(targetItem.Preview.ItemId))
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
                            Status = changedItem.Preview.Status == SeedImportStatus.Unchanged ? SeedImportStatus.Update : changedItem.Preview.Status,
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
                    if (itemErrors.Length > 0) item.Preview = item.Preview with { Status = SeedImportStatus.Conflict, Errors = itemErrors };
                }
                return [];
            }
            return errors;
        }
        private static Muscle? ResolveReference(IReadOnlyList<Muscle> catalog, SeedEntityReferenceJsonDto reference, SeedExecutionOptions options)
        {
            if (reference.Id.HasValue && !options.IgnoreReferenceIds)
            {
                return catalog.FirstOrDefault(entity => entity.Id.Value == reference.Id.Value);
            }

            var nameKey = reference.NameKey;
            if (string.IsNullOrWhiteSpace(nameKey))
            {
                if (string.IsNullOrWhiteSpace(reference.Name))
                {
                    return null;
                }
                nameKey = PRLab.Domain.Utilities.FormatingUtilities.NormalizeNameKey(reference.Name);
            }
            return catalog.FirstOrDefault(entity => entity.NameKey == nameKey);
        }

        private static void AddResolvedReference(PreparedItem item, Muscle target)
        {
            var snapshot = item.Preview.Resolved!;
            if (snapshot.Entity.Antagonists.Any(reference => reference.Id == target.Id.Value)) return;
            item.Preview = item.Preview with { Resolved = snapshot with { Entity = snapshot.Entity with
            {
                Antagonists = [..snapshot.Entity.Antagonists, new SeedEntityReferenceJsonDto { Id = target.Id.Value, Name = target.Name, NameKey = target.NameKey }]
            } } };
        }
    }
}
