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
    public Task<SeedImportPreview<WorkoutSeedJsonDto>> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default) =>
        new WorkoutImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<SeedImportExecutionResult<WorkoutSeedJsonDto>> ExecuteAsync(string json, SeedExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new WorkoutImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    private sealed class WorkoutImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveSeedImport<Workout, WorkoutSeedJsonDto>(dbOptions, userService, logger)
    {
        private ExerciseSeedCatalog exercises = null!;
        private EquipmentSeedCatalog equipment = null!;
        private HashSet<WorkoutBlockId> sharedBlocks = [];
        private readonly Dictionary<Workout, (WorkoutSeedJsonDto Input, SeedExecutionOptions Options)> sources = new(ReferenceEqualityComparer.Instance);

        protected override string EntityName => "Workout";
        protected override BaseJsonSeedFactory<Workout, WorkoutSeedJsonDto> CreateFactory(ISeedJsonSource source) =>
            new JsonWorkoutSeedFactory(UserService, source, new WorkoutSeedRelationResolver(), exercises, equipment);

        protected override async Task<BaseJsonSeedFactory<Workout, WorkoutSeedJsonDto>> CreateFactoryAsync(
            PRLabPgDBContext db, ISeedJsonSource source, CancellationToken ct)
        {
            exercises = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct);
            equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
            sharedBlocks = (await db.WorkoutBlockAssignments.GroupBy(assignment => assignment.WorkoutBlockId)
                .Where(group => group.Count() > 1).Select(group => group.Key).ToArrayAsync(ct)).ToHashSet();
            return CreateFactory(source);
        }

        protected override SeedItem<Workout> CreateSeedItem(BaseJsonSeedFactory<Workout, WorkoutSeedJsonDto> factory,
            SeedExecutionOptions options, WorkoutSeedJsonDto dto)
        {
            if (!options.IgnoreTopLevelIds) WorkoutSeedUpsert.ValidateIdentities(dto);
            var seed = factory.ToSeedItem(options, dto);
            sources.Add(seed.Entity, (dto, options));
            WorkoutSeedUpsert.SetNestedIdentities(seed.Entity, dto, options.IgnoreTopLevelIds, exercises);
            return seed;
        }

        protected override SeedImportIdentity Identity(WorkoutSeedJsonDto dto)
        {
            if (dto.Blocks is null || dto.Blocks.Any(assignment => assignment is null || assignment.Block is null ||
                assignment.Block.BlockRepeatPrescription is null || assignment.Block.Segments is null ||
                assignment.Block.Segments.Any(segment => segment is null || segment.Intent is null || segment.Steps is null ||
                    segment.Steps.Any(step => step is null))))
            {
                throw new ArgumentException("Workout blocks, segments and steps must contain valid entries, not null values.");
            }
            WorkoutSeedUpsert.ValidateContents(dto);
            return new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        }

        protected override WorkoutSeedJsonDto ToDto(Workout entity) => WorkoutSeedJsonDto.FromWorkout(entity, equipment);
        protected override Task<Workout?> FindExistingAsync(PRLabPgDBContext db, Workout entity, bool track, CancellationToken ct) =>
            (track ? db.Workouts.ForFullWrite() : db.Workouts.ForFullRead())
                .FirstOrDefaultAsync(existing => existing.NameKey == entity.NameKey, ct);
        protected override Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct) =>
            db.Workouts.AnyAsync(entity => entity.Id == WorkoutId.FromGuid(id), ct);

        protected override SeedImportStatus DetermineAndApply(SeedItem<Workout> item, Workout? existing, Func<User> seedUser)
        {
            var source = sources[item.Entity];
            return WorkoutSeedUpsert.DetermineAndApply(item, existing, source.Input, source.Options,
                (dto, options) => CreateFactory(new EmptySource()).ToSeedItem(options, dto).Entity,
                exercises, equipment, sharedBlocks, seedUser);
        }

        protected override async Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<Workout> item,
            Workout? existing, Func<User> seedUser, CancellationToken ct)
        {
            var trackedExercises = await db.Exercises.ForFullWrite().ToListAsync(ct);
            exercises = new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>(trackedExercises,
                exercise => exercise.Id, exercise => exercise.NameKey));
            if (existing is null)
            {
                var source = sources[item.Entity];
                WorkoutSeedUpsert.SetNestedIdentities(item.Entity, source.Input, source.Options.IgnoreTopLevelIds, exercises);
            }
            var status = DetermineAndApply(item, existing, seedUser);
            if (status == SeedImportStatus.Create) await db.Workouts.AddAsync(item.Entity, ct);
            if (status is SeedImportStatus.Create or SeedImportStatus.Update)
                await EquipmentConfigurationReferences.ValidateWorkoutAsync(db, existing ?? item.Entity, ct);
            return status;
        }

        protected override Task SaveChangesAsync(PRLabPgDBContext db, CancellationToken ct) =>
            new WorkoutRepository(db).SaveOrderedAggregateAsync(ct);
        protected override SeedImportSnapshot<WorkoutSeedJsonDto>? ExecutionSnapshot(
            SeedImportItem<WorkoutSeedJsonDto> actual, SeedImportItem<WorkoutSeedJsonDto> prepared) => actual.Resolved;

        protected override IReadOnlyList<string> FindEntityChangedFields(WorkoutSeedJsonDto before, WorkoutSeedJsonDto after)
        {
            var fields = new List<string>();
            if (!WorkoutSeedComparison.Same(before.EstimatedDuration, after.EstimatedDuration))
                fields.Add(nameof(Workout.EstimatedDuration));
            if (!WorkoutSeedComparison.Same(before.Blocks, after.Blocks)) fields.Add(nameof(Workout.Blocks));
            return fields;
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db,
            IReadOnlyList<PreparedItem> items, SeedExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            if (selection is not null) return [];
            var eligible = items.Where(item => item.Preview.Status is SeedImportStatus.Create or SeedImportStatus.Update).ToArray();
            foreach (var item in eligible)
            {
                try
                {
                    await using var validationDb = new PRLabPgDBContext(dbOptions);
                    var existing = await FindExistingAsync(validationDb, item.Seed!.Entity, true, ct);
                    if (!options.IgnoreTopLevelIds)
                    {
                        var input = sources[item.Seed.Entity].Input;
                        var normalized = item.Preview.Existing is { } previous
                            ? WorkoutSeedUpsert.Normalize(input, previous.Entity, false) : input;
                        await WorkoutSeedUpsert.ValidatePersistedIdentitiesAsync(validationDb, normalized, item.Preview.Existing?.Entity, ct);
                    }
                    DetermineAndApply(item.Seed, existing, () => UserService.GetSystemAdminUser("Seed"));
                    await EquipmentConfigurationReferences.ValidateWorkoutAsync(validationDb, existing ?? item.Seed.Entity, ct);
                    await ValidateLoadReferencesAsync(validationDb, existing ?? item.Seed.Entity, ct);
                    await WorkoutSeedUpsert.ValidatePersistedIdentitiesAsync(validationDb, item.Preview.Resolved!.Entity,
                        item.Preview.Existing?.Entity, ct);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    AddConflict(item, exception.Message);
                }
            }
            WorkoutSeedUpsert.ValidateBatchIdentities(eligible.Select(item => (Resolved: item.Preview.Resolved!.Entity, Existing: item.Preview.Existing?.Entity)).ToArray(),
                (id, message) => AddConflict(eligible.Single(item => item.Preview.Resolved!.Entity.Id == id), message));
            return [];
        }

        private static async Task ValidateLoadReferencesAsync(PRLabPgDBContext db, Workout workout, CancellationToken ct)
        {
            var references = workout.Blocks.SelectMany(assignment => assignment.WorkoutBlock.Segments)
                .SelectMany(segment => segment.Steps).Select(step => step.Prescription).OfType<PRLab.Domain.Model.Value.Prescription.Workout.WorkoutStepPrescription>()
                .SelectMany(prescription => (prescription.Partition?.RepeatDetails.Select(repeat => repeat.LoadTarget) ?? []).Append(prescription.LoadTarget))
                .Select(load => load?.LoadReference).OfType<PRLab.Domain.Model.Value.Prescription.Load.LoadReference>().ToArray();
            foreach (var id in references.Select(reference => reference.ExerciseId).OfType<ExerciseId>().Distinct())
            {
                if (!await db.Exercises.AnyAsync(exercise => exercise.Id == id && !exercise.Audit.IsDeleted, ct))
                    throw new ArgumentException($"Referenced load exercise '{id}' was not found.");
            }
            foreach (var id in references.Select(reference => reference.MovementId).OfType<MovementId>().Distinct())
            {
                if (!await db.Movements.AnyAsync(movement => movement.Id == id && !movement.Audit.IsDeleted, ct))
                    throw new ArgumentException($"Referenced load movement '{id}' was not found.");
            }
        }

        private sealed class EmptySource : ISeedJsonSource
        {
            public string ReadJson(EntityType entity) => "[]";
        }
    }
}
