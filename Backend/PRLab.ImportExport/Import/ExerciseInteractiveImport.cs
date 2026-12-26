using PRLab.Application.Models.Import;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;

using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.Import;

public sealed class ExerciseInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public Task<EntityImportPreview<ExerciseImportJsonDto>> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct = default) =>
        new ExerciseImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<EntityImportExecutionResult<ExerciseImportJsonDto>> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new ExerciseImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    public Task<EntityImportPreview<ExerciseImportJsonDto>> PreviewAsync(EntityImportDocument<ExerciseImportJsonDto> document, ImportExecutionOptions options, CancellationToken ct = default) =>
        new ExerciseImportPipeline(dbOptions, userService, logger).PreviewAsync(document, options, ct);

    public Task<EntityImportExecutionResult<ExerciseImportJsonDto>> ExecuteAsync(EntityImportDocument<ExerciseImportJsonDto> document, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new ExerciseImportPipeline(dbOptions, userService, logger).ExecuteAsync(document, options, selectedItemIds, ct);

    private sealed class ExerciseImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveEntityImport<Exercise, ExerciseImportJsonDto>(dbOptions, userService, logger)
    {
        private MovementSeedCatalog movements = null!;
        private EquipmentSeedCatalog equipment = null!;

        protected override string EntityName => "Exercise";
        protected override BaseJsonImportFactory<Exercise, ExerciseImportJsonDto> CreateFactory() =>
            new JsonExerciseImportFactory(UserService, null, new ExerciseImportRelationResolver(), movements, equipment);

        protected override async Task<BaseJsonImportFactory<Exercise, ExerciseImportJsonDto>> CreateFactoryAsync(PRLabPgDBContext db, CancellationToken ct)
        {
            movements = await SeedCatalogBuilder.CreateMovementCatalog(db, ct);
            equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
            return CreateFactory();
        }

        protected override async Task<ImportExecutionOptions> PrepareOptionsAsync(PRLabPgDBContext db, ImportExecutionOptions options, CancellationToken ct) =>
            options with { LoadReferences = new LoadReferenceCatalogs(await SeedCatalogBuilder.CreateExerciseCatalog(db, ct), movements) };

        protected override EntityImportIdentity Identity(ExerciseImportJsonDto dto)
        {
            if (dto.Steps is null || dto.Steps.Any(step => step is null || step.Movement is null || step.Target is null ||
                step.EquipmentConfigurations?.Any(configuration => configuration is null) == true ||
                step.AssistanceConfigurations?.Any(configuration => configuration is null) == true ||
                step.ExecutionDetails is { } execution && (execution.PositionExecutions is null || execution.PositionExecutions.Any(position => position is null))))
            {
                throw new ArgumentException("Exercise steps, references and prescriptions must contain valid entries, not null values.");
            }
            return new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        }

        protected override ExerciseImportJsonDto ToDto(Exercise entity)
        {
            var dto = ExerciseImportJsonDto.FromExercise(entity, equipment);
            return dto with { Steps = dto.Steps.Select(step => step with
            {
                Movement = EntityReferenceJsonDto.FromMovement(movements.GetRequiredById(MovementId.FromGuid(step.Movement.Id!.Value)))
            }).ToArray() };
        }

        protected override Task<Exercise?> FindByNameAsync(PRLabPgDBContext db, string nameKey, bool track, CancellationToken ct) =>
            (track ? db.Exercises.ForFullWrite() : db.Exercises.ForFullRead()).WithAliases().SingleOrDefaultAsync(entity => entity.NameKey == nameKey, ct);
        protected override Task<Exercise?> FindByIdAsync(PRLabPgDBContext db, Guid id, bool track, CancellationToken ct) =>
            (track ? db.Exercises.ForFullWrite() : db.Exercises.ForFullRead()).WithAliases().SingleOrDefaultAsync(entity => entity.Id == ExerciseId.FromGuid(id), ct);
        protected override EntityImportStatus DetermineAndApply(EntityImportCandidate<Exercise> item, Exercise? existing, Func<User> seedUser) =>
            ExerciseImportUpsert.DetermineAndApply(item, existing, movements, seedUser);
        protected override async Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<Exercise> item, Exercise? existing,
            Func<User> seedUser, CancellationToken ct)
        {
            var status = await ExerciseImportUpsert.ApplyAsync(db, item, existing, movements, seedUser, ct);
            if (status is EntityImportStatus.Create or EntityImportStatus.Update)
                await ValidateLoadReferencesAsync(db, existing ?? item.Entity, ct);
            return status;
        }

        private static Task ValidateLoadReferencesAsync(PRLabPgDBContext db, Exercise exercise, CancellationToken ct) =>
            ImportLoadReferenceValidator.ValidateAsync(db, exercise.Steps.Select(step => step.LoadTarget.LoadReference)
                .OfType<PRLab.Domain.Model.Value.Prescription.Load.LoadReference>().ToArray(), ct);

        protected override EntityImportSnapshot<ExerciseImportJsonDto>? ExecutionSnapshot(EntityImportItem<ExerciseImportJsonDto> actual, EntityImportItem<ExerciseImportJsonDto> prepared) => actual.Resolved;

        protected override IReadOnlyList<string> FindEntityChangedFields(ExerciseImportJsonDto before, ExerciseImportJsonDto after)
        {
            var fields = new List<string>();
            if (!(before.Aliases ?? []).SequenceEqual(after.Aliases ?? [])) fields.Add(nameof(Exercise.Aliases));
            var previous = JsonSerializer.Serialize(before.Steps);
            if (previous != JsonSerializer.Serialize(after.Steps)) fields.Add(nameof(Exercise.Steps));
            return fields;
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items,
            ImportExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            if (selection is not null) return [];
            var eligible = items.Where(item => item.Preview.Status is EntityImportStatus.Create or EntityImportStatus.Update or EntityImportStatus.Unchanged).ToArray();
            await ValidateNewStepIdentitiesAsync(db, eligible, ct);
            foreach (var item in eligible.Where(item => item.Preview.Status is EntityImportStatus.Create or EntityImportStatus.Update))
            {
                try
                {
                    await using var validationDb = new PRLabPgDBContext(dbOptions);
                    var existing = await ResolveExistingAsync(validationDb, item.Seed!.Entity, true, ct);
                    if (existing is null)
                    {
                        await PRLab.Infrastructure.DB.Repositories.Entity.EquipmentConfigurationReferences.ValidateExerciseAsync(validationDb, item.Seed.Entity, ct);
                    }
                    else
                    {
                        await ExerciseImportUpsert.ApplyAsync(validationDb, item.Seed, existing, movements, SeedUser, ct);
                    }
                    await ValidateLoadReferencesAsync(validationDb, existing ?? item.Seed.Entity, ct);
                }
                catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
                {
                    AddConflict(item, exception.Message);
                }
            }
            return [];
        }

        private static async Task ValidateNewStepIdentitiesAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items, CancellationToken ct)
        {
            var steps = items.Where(item => item.Preview.Status == EntityImportStatus.Create)
                .SelectMany(item => item.Seed!.Entity.Steps.Select(step => (Item: item, Step: step))).ToArray();
            foreach (var group in steps.GroupBy(entry => entry.Step.Id).Where(group => group.Count() > 1))
            {
                foreach (var entry in group) AddConflict(entry.Item, $"Exercise step ID '{entry.Step.Id}' is used by multiple import entries.");
            }
            var ids = steps.Select(entry => entry.Step.Id).ToArray();
            var assigned = await db.Set<ExerciseSteps>().AsNoTracking().Where(step => ids.Contains(step.Id)).Select(step => step.Id).ToArrayAsync(ct);
            foreach (var entry in steps.Where(entry => assigned.Contains(entry.Step.Id)))
            {
                AddConflict(entry.Item, $"Exercise step ID '{entry.Step.Id}' already belongs to an existing exercise.");
            }
        }
    }
}
