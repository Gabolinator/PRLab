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

namespace PRLab.ImportExport.Import;

public sealed class ExerciseInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public Task<SeedImportPreview<ExerciseSeedJsonDto>> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default) =>
        new ExerciseImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<SeedImportExecutionResult<ExerciseSeedJsonDto>> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new ExerciseImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    private sealed class ExerciseImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveSeedImport<Exercise, ExerciseSeedJsonDto>(dbOptions, userService, logger)
    {
        private MovementSeedCatalog movements = null!;
        private EquipmentSeedCatalog equipment = null!;

        protected override string EntityName => "Exercise";
        protected override BaseJsonSeedFactory<Exercise, ExerciseSeedJsonDto> CreateFactory(ISeedJsonSource source) =>
            new JsonExerciseSeedFactory(UserService, source, new ExerciseSeedRelationResolver(), movements, equipment);

        protected override async Task<BaseJsonSeedFactory<Exercise, ExerciseSeedJsonDto>> CreateFactoryAsync(PRLabPgDBContext db, ISeedJsonSource source, CancellationToken ct)
        {
            movements = await SeedCatalogBuilder.CreateMovementCatalog(db, ct);
            equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
            return CreateFactory(source);
        }

        protected override SeedImportIdentity Identity(ExerciseSeedJsonDto dto)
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

        protected override ExerciseSeedJsonDto ToDto(Exercise entity)
        {
            var dto = ExerciseSeedJsonDto.FromExercise(entity, equipment);
            return dto with { Steps = dto.Steps.Select(step => step with
            {
                Movement = SeedEntityReferenceJsonDto.FromMovement(movements.GetRequiredById(MovementId.FromGuid(step.Movement.Id!.Value)))
            }).ToArray() };
        }

        protected override Task<Exercise?> FindExistingAsync(PRLabPgDBContext db, Exercise entity, bool track, CancellationToken ct) =>
            ExerciseSeedUpsert.FindExistingAsync(db, entity, track, ct);
        protected override Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct) =>
            db.Exercises.AnyAsync(entity => entity.Id == ExerciseId.FromGuid(id), ct);
        protected override SeedImportStatus DetermineAndApply(SeedItem<Exercise> item, Exercise? existing, Func<User> seedUser) =>
            ExerciseSeedUpsert.DetermineAndApply(item, existing, movements, seedUser);
        protected override Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<Exercise> item, Exercise? existing, Func<User> seedUser, CancellationToken ct) =>
            ExerciseSeedUpsert.ApplyAsync(db, item, existing, movements, seedUser, ct);
        protected override SeedImportSnapshot<ExerciseSeedJsonDto>? ExecutionSnapshot(SeedImportItem<ExerciseSeedJsonDto> actual, SeedImportItem<ExerciseSeedJsonDto> prepared) => actual.Resolved;

        protected override IReadOnlyList<string> FindEntityChangedFields(ExerciseSeedJsonDto before, ExerciseSeedJsonDto after)
        {
            var fields = new List<string>();
            if (!(before.Aliases ?? []).SequenceEqual(after.Aliases ?? [])) fields.Add(nameof(Exercise.Aliases));
            var previous = JsonSerializer.Serialize(before.Steps);
            if (previous != JsonSerializer.Serialize(after.Steps)) fields.Add(nameof(Exercise.Steps));
            return fields;
        }

        protected override async Task<IReadOnlyList<string>> ResolveRelationsAsync(PRLabPgDBContext db, IReadOnlyList<PreparedItem> items,
            SeedExecutionOptions options, HashSet<string>? selection, CancellationToken ct)
        {
            if (selection is not null) return [];
            var eligible = items.Where(item => item.Preview.Status is SeedImportStatus.Create or SeedImportStatus.Update or SeedImportStatus.Unchanged).ToArray();
            await ValidateNewStepIdentitiesAsync(db, eligible, ct);
            foreach (var item in eligible.Where(item => item.Preview.Status is SeedImportStatus.Create or SeedImportStatus.Update))
            {
                try
                {
                    await using var validationDb = new PRLabPgDBContext(dbOptions);
                    var existing = await ExerciseSeedUpsert.FindExistingAsync(validationDb, item.Seed!.Entity, true, ct);
                    if (existing is null)
                    {
                        await PRLab.Infrastructure.DB.Repositories.Entity.EquipmentConfigurationReferences.ValidateExerciseAsync(validationDb, item.Seed.Entity, ct);
                    }
                    else
                    {
                        await ExerciseSeedUpsert.ApplyAsync(validationDb, item.Seed, existing, movements, () => UserService.GetSystemAdminUser("Seed"), ct);
                    }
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
            var steps = items.Where(item => item.Preview.Status == SeedImportStatus.Create)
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
