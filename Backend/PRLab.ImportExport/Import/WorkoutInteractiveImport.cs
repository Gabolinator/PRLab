using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.DB.Repositories.Entity;

namespace PRLab.ImportExport.Import;

public sealed class WorkoutInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public Task<EntityImportPreview<WorkoutImportJsonDto>> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct = default) =>
        new WorkoutImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<EntityImportExecutionResult<WorkoutImportJsonDto>> ExecuteAsync(string json, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new WorkoutImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    public Task<EntityImportPreview<WorkoutImportJsonDto>> PreviewAsync(EntityImportDocument<WorkoutImportJsonDto> document, ImportExecutionOptions options, CancellationToken ct = default) =>
        new WorkoutImportPipeline(dbOptions, userService, logger).PreviewAsync(document, options, ct);

    public Task<EntityImportExecutionResult<WorkoutImportJsonDto>> ExecuteAsync(EntityImportDocument<WorkoutImportJsonDto> document, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new WorkoutImportPipeline(dbOptions, userService, logger).ExecuteAsync(document, options, selectedItemIds, ct);

    private sealed class WorkoutImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveEntityImport<Workout, WorkoutImportJsonDto>(dbOptions, userService, logger)
    {
        private ExerciseSeedCatalog exercises = null!;
        private EquipmentSeedCatalog equipment = null!;
        private HashSet<WorkoutBlockId> sharedBlocks = [];
        private readonly Dictionary<Workout, (WorkoutImportJsonDto Input, ImportExecutionOptions Options)> sources = new(ReferenceEqualityComparer.Instance);

        private readonly Dictionary<Workout, Workout> applied = new(ReferenceEqualityComparer.Instance);

        protected override string EntityName => "Workout";
        protected override bool MatchByName => false;
        protected override BaseJsonImportFactory<Workout, WorkoutImportJsonDto> CreateFactory() =>
            new JsonWorkoutImportFactory(UserService, null, new WorkoutImportRelationResolver(), exercises, equipment);

        protected override async Task<BaseJsonImportFactory<Workout, WorkoutImportJsonDto>> CreateFactoryAsync(
            PRLabPgDBContext db, CancellationToken ct)
        {
            exercises = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct);
            equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
            sharedBlocks = (await db.WorkoutBlockAssignments.GroupBy(assignment => assignment.WorkoutBlockId)
                .Where(group => group.Count() > 1).Select(group => group.Key).ToArrayAsync(ct)).ToHashSet();
            return CreateFactory();
        }

        protected override EntityImportCandidate<Workout> CreateCandidate(BaseJsonImportFactory<Workout, WorkoutImportJsonDto> factory,
            ImportExecutionOptions options, WorkoutImportJsonDto dto)
        {
            if (!options.IgnoreTopLevelIds) WorkoutImportUpsert.ValidateIdentities(dto);
            var seed = factory.CreateImportCandidate(options, dto);
            sources.Add(seed.Entity, (dto, options));
            WorkoutImportUpsert.SetNestedIdentities(seed.Entity, dto, options.IgnoreTopLevelIds, exercises);
            return seed;
        }

        protected override async Task<ImportExecutionOptions> PrepareOptionsAsync(PRLabPgDBContext db, ImportExecutionOptions options, CancellationToken ct) =>
            options with { LoadReferences = new LoadReferenceCatalogs(exercises, await SeedCatalogBuilder.CreateMovementCatalog(db, ct)) };

        protected override EntityImportIdentity Identity(WorkoutImportJsonDto dto)
        {
            if (dto.Blocks is null || dto.Blocks.Any(assignment => assignment is null || assignment.Block is null ||
                assignment.Block.BlockRepeatPrescription is null || assignment.Block.Segments is null ||
                assignment.Block.Segments.Any(segment => segment is null || segment.Intent is null || segment.Steps is null ||
                    segment.Steps.Any(step => step is null))))
            {
                throw new ArgumentException("Workout blocks, segments and steps must contain valid entries, not null values.");
            }
            WorkoutImportUpsert.ValidateContents(dto);
            return new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        }

        protected override WorkoutImportJsonDto ToDto(Workout entity) => WorkoutImportJsonDto.FromWorkout(entity, equipment);
        protected override Task<Workout?> FindByNameAsync(PRLabPgDBContext db, string nameKey, bool track, CancellationToken ct) =>
            (track ? db.Workouts.ForFullWrite() : db.Workouts.ForFullRead()).SingleOrDefaultAsync(entity => entity.NameKey == nameKey, ct);
        protected override Task<Workout?> FindByIdAsync(PRLabPgDBContext db, Guid id, bool track, CancellationToken ct) =>
            (track ? db.Workouts.ForFullWrite() : db.Workouts.ForFullRead()).SingleOrDefaultAsync(entity => entity.Id == WorkoutId.FromGuid(id), ct);

        protected override EntityImportStatus DetermineAndApply(EntityImportCandidate<Workout> item, Workout? existing, Func<User> seedUser)
        {
            var source = sources[item.Entity];
            return WorkoutImportUpsert.DetermineAndApply(item, existing, source.Input, source.Options,
                (dto, options) => CreateFactory().CreateImportCandidate(options, dto).Entity,
                exercises, equipment, sharedBlocks, seedUser);
        }

        protected override async Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<Workout> item,
            Workout? existing, Func<User> seedUser, CancellationToken ct)
        {
            var trackedExercises = await db.Exercises.ForFullWrite().ToListAsync(ct);
            exercises = new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>(trackedExercises,
                exercise => exercise.Id, exercise => exercise.NameKey));
            if (existing is null)
            {
                var source = sources[item.Entity];
                WorkoutImportUpsert.SetNestedIdentities(item.Entity, source.Input, source.Options.IgnoreTopLevelIds, exercises);
            }
            var status = DetermineAndApply(item, existing, seedUser);
            if (status == EntityImportStatus.Create) await db.Workouts.AddAsync(item.Entity, ct);
            if (status is EntityImportStatus.Create or EntityImportStatus.Update)
            {
                await EquipmentConfigurationReferences.ValidateWorkoutAsync(db, existing ?? item.Entity, ct);
                await ValidateLoadReferencesAsync(db, existing ?? item.Entity, ct);
            }
            applied[item.Entity] = existing ?? item.Entity;
            return status;
        }

        protected override Task SaveChangesAsync(PRLabPgDBContext db, CancellationToken ct) =>
            new WorkoutRepository(db).SaveOrderedAggregateAsync(ct);
        protected override EntityImportSnapshot<WorkoutImportJsonDto>? ExecutionSnapshot(
            EntityImportItem<WorkoutImportJsonDto> actual, EntityImportItem<WorkoutImportJsonDto> prepared) => actual.Resolved;

        protected override IReadOnlyList<string> FindEntityChangedFields(WorkoutImportJsonDto before, WorkoutImportJsonDto after)
        {
            var fields = new List<string>();
            if (!WorkoutImportComparison.Same(before.EstimatedDuration, after.EstimatedDuration))
                fields.Add(nameof(Workout.EstimatedDuration));
            if (!WorkoutImportComparison.Same(before.Blocks, after.Blocks)) fields.Add(nameof(Workout.Blocks));
            return fields;
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db,
            IReadOnlyList<PreparedItem> items, ImportExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            if (selection is not null)
            {
                var selected = items.Where(item => item.Seed is not null && selection.Contains(item.Preview.ItemId) && applied.ContainsKey(item.Seed.Entity))
                    .Select(item => (Item: item, Workout: applied[item.Seed!.Entity])).ToArray();
                await CheckDuplicatesAsync(db, selected, ct);
                return selected.Where(pair => pair.Item.Preview.Status == EntityImportStatus.Conflict)
                    .SelectMany(pair => pair.Item.Preview.Errors).ToArray();
            }

            var resolvedWorkouts = new List<(PreparedItem Item, Workout Workout)>();
            var eligible = items.Where(item => item.Preview.Status is EntityImportStatus.Create or EntityImportStatus.Update ||
                item.Preview.Status == EntityImportStatus.Unchanged && item.Preview.Input?.CheckForEquivalentContent == true).ToArray();
            foreach (var item in eligible)
            {
                try
                {
                    await using var validationDb = new PRLabPgDBContext(dbOptions);
                    var existing = await ResolveExistingAsync(validationDb, item.Seed!.Entity, true, ct);
                    if (!sources[item.Seed!.Entity].Options.IgnoreTopLevelIds)
                    {
                        var input = sources[item.Seed.Entity].Input;
                        var normalized = item.Preview.Existing is { } previous
                            ? WorkoutImportUpsert.Normalize(input, previous.Entity, false) : input;
                        await WorkoutImportUpsert.ValidatePersistedIdentitiesAsync(validationDb, normalized, item.Preview.Existing?.Entity, ct);
                    }
                    DetermineAndApply(item.Seed, existing, SeedUser);
                    await EquipmentConfigurationReferences.ValidateWorkoutAsync(validationDb, existing ?? item.Seed.Entity, ct);
                    await ValidateLoadReferencesAsync(validationDb, existing ?? item.Seed.Entity, ct);
                    await WorkoutImportUpsert.ValidatePersistedIdentitiesAsync(validationDb, item.Preview.Resolved!.Entity,
                        item.Preview.Existing?.Entity, ct);
                    resolvedWorkouts.Add((item, existing ?? item.Seed!.Entity));
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    AddConflict(item, exception.Message);
                }
            }
            WorkoutImportUpsert.ValidateBatchIdentities(eligible.Select(item => (Resolved: item.Preview.Resolved!.Entity, Existing: item.Preview.Existing?.Entity)).ToArray(),
                (id, message) => AddConflict(eligible.Single(item => item.Preview.Resolved!.Entity.Id == id), message));
            await CheckDuplicatesAsync(db, resolvedWorkouts, ct);
            return [];
        }

        private async Task CheckDuplicatesAsync(PRLabPgDBContext db, IReadOnlyCollection<(PreparedItem Item, Workout Workout)> proposed, CancellationToken ct)
        {
            var analyzed = proposed.Where(pair => pair.Item.Preview.Input?.CheckForEquivalentContent == true &&
                pair.Item.Preview.Status is EntityImportStatus.Create or EntityImportStatus.Update or EntityImportStatus.Unchanged).ToArray();
            if (analyzed.Length == 0) return;

            var fingerprints = new PRLab.Application.WorkoutFingerprinting.WorkoutFingerprintService();
            foreach (var group in analyzed.GroupBy(pair => pair.Workout.Ownership.OwnerUserId))
            {
                var owner = group.Key;
                var current = await db.Workouts.ForFullRead()
                    .Where(workout => workout.Ownership.OwnerUserId == owner).ToListAsync(ct);
                foreach (var pair in group)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var fingerprint = fingerprints.CalculateFingerprint(pair.Workout);
                        var targetId = pair.Item.Preview.Existing?.Entity.Id;
                        var existing = current.Where(workout => workout.Id.Value != targetId && SameScope(workout, pair.Workout))
                            .FirstOrDefault(workout => fingerprints.CalculateFingerprint(workout) == fingerprint);
                        if (existing is not null)
                            AddConflict(pair.Item, $"Equivalent workout content already exists (workout {existing.Id.Value}).");

                        if (proposed.Any(other => !ReferenceEquals(other.Item, pair.Item) && SameScope(other.Workout, pair.Workout) &&
                            fingerprints.CalculateFingerprint(other.Workout) == fingerprint))
                            AddConflict(pair.Item, "Equivalent workout content occurs in another import entry.");
                    }
                    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
                    {
                        AddConflict(pair.Item, $"Corrected workout content could not be compared: {exception.Message}");
                    }
                }
            }
        }

        private static bool SameScope(Workout first, Workout second) =>
            first.Ownership.OwnerUserId == second.Ownership.OwnerUserId &&
            (first.Ownership.OwnerUserId.HasValue || first.Ownership.IsBuiltIn && second.Ownership.IsBuiltIn);
        private static async Task ValidateLoadReferencesAsync(PRLabPgDBContext db, Workout workout, CancellationToken ct)
        {
            var references = workout.Blocks.SelectMany(assignment => assignment.WorkoutBlock.Segments)
                .SelectMany(segment => segment.Steps).Select(step => step.Prescription).OfType<PRLab.Domain.Model.Value.Prescription.Workout.WorkoutStepPrescription>()
                .SelectMany(prescription => (prescription.Partition?.RepeatDetails.Select(repeat => repeat.LoadTarget) ?? []).Append(prescription.LoadTarget))
                .Select(load => load?.LoadReference).OfType<PRLab.Domain.Model.Value.Prescription.Load.LoadReference>().ToArray();
            await ImportLoadReferenceValidator.ValidateAsync(db, references, ct);
        }

    }
}
