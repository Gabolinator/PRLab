using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Workout;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Relations.Interface;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.FromJson.Factory;

public sealed class JsonWorkoutImportFactory(
    ISystemUserProvider userService,
    ISeedJsonSource? source,
    IWorkoutImportRelationResolver relationResolver,
    ExerciseSeedCatalog? exerciseCatalog = null,
    EquipmentSeedCatalog? equipmentCatalog = null)
    : BaseJsonImportFactory<Workout, WorkoutImportJsonDto>(userService, source), IWorkoutSeedFactory
{
    protected override EntityType Entity => EntityType.Workout;

    public override EntityImportCandidate<Workout> CreateImportCandidate(ImportExecutionOptions options, WorkoutImportJsonDto seedDto)
    {
        if (exerciseCatalog is not null)
        {
            return CreateImportCandidate(options, seedDto, exerciseCatalog, equipmentCatalog);
        }
        throw new NotSupportedException(
            "Workout seeds require an exercise catalog. Use CreateInitialData(...catalog).");
    }

    public override void Validate(WorkoutImportJsonDto seedDto)
        => WorkoutImportValidator.Validate(seedDto);

    public IReadOnlyList<EntityImportCandidate<Workout>> CreateInitialData(
        SeedExecutionOptions options,
        ExerciseSeedCatalog catalog, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var seedDtos = LoadSeedDtos();

        return seedDtos
            .Select(seedDto => CreateImportCandidate(options, seedDto, catalog, equipment))
            .ToList();
    }

    private EntityImportCandidate<Workout> CreateImportCandidate(
        ImportExecutionOptions options,
        WorkoutImportJsonDto seedDto,
        ExerciseSeedCatalog catalog, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seedDto);
        ArgumentNullException.ThrowIfNull(catalog);

        Validate(seedDto);

        var description = seedDto.Description is null
            ? Description.None()
            : seedDto.Description.ToDescription();

        var workout = CreateWorkout(
            options,
            seedDto,
            description);

        ApplyEstimatedDuration(
            workout,
            seedDto);

        relationResolver.ApplyRelations(
            workout,
            seedDto,
            catalog,
            options,
            GetActor(options),
            equipment);

        return new EntityImportCandidate<Workout>(
            SeedKeyGenerator.GenerateWorkoutKey(workout),
            workout,
            options.ResolveAction(seedDto.Action));
    }

    private Workout CreateWorkout(
        ImportExecutionOptions options,
        WorkoutImportJsonDto seedDto,
        Description description)
    {
        var shouldUseSeedId =
            seedDto.Id.HasValue &&
            !options.IgnoreTopLevelIds;

        return seedDto.Origin switch
        {
            DataOrigin.BuiltIn when shouldUseSeedId => Workout.NewBuiltInWithId(
                id: WorkoutId.FromGuid(seedDto.Id!.Value),
                name: seedDto.Name,
                description: description,
                createdBy: GetActor(options),
                visibilityScope: seedDto.VisibilityScope),

            DataOrigin.BuiltIn => Workout.NewBuiltIn(
                name: seedDto.Name,
                description: description,
                createdBy: GetActor(options),
                visibilityScope: seedDto.VisibilityScope),

            DataOrigin.Imported => Workout.NewImported(seedDto.Name, description, GetDestinationOwner(options, seedDto), CreateProvenance(seedDto, options), seedDto.VisibilityScope, createdBy: GetActor(options)),
            DataOrigin.UserCreated => Workout.NewUserCreated(seedDto.Name, description, GetDestinationOwner(options, seedDto), seedDto.VisibilityScope, createdBy: GetActor(options)),
            DataOrigin.CoachCreated => Workout.NewCoachCreated(seedDto.Name, description, GetDestinationOwner(options, seedDto), seedDto.VisibilityScope, createdBy: GetActor(options)),
            _ => throw new InvalidOperationException("Unsupported data origin.")
        };
    }

    private static ImportProvenance CreateProvenance(WorkoutImportJsonDto dto, ImportExecutionOptions options)
    {
        if (dto.Provenance is not { } source)
            return ImportProvenance.New(ImportSourceType.JsonFile, DateTimeOffset.UtcNow, options.SourceName)
                .WithSourceItem(null, options.SourceFingerprint);
        return ImportProvenance.New(source.SourceType, source.ImportedAt, source.SourceName, source.SourceIdentifier, source.ImportProfile)
            .WithSourceItem(source.SourceItemIdentifier, source.SourceFingerprint, source.SourceDate)
            .WithProfileFingerprint(source.ImportProfileFingerprint);
    }

    private static void ApplyEstimatedDuration(
        Workout workout,
        WorkoutImportJsonDto seedDto)
    {
        if (seedDto.EstimatedDuration is null)
        {
            return;
        }

        workout.ChangeEstimatedDuration(
            seedDto.EstimatedDuration.ToEstimatedDuration());
    }
}
