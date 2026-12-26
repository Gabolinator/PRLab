using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Exercise;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Relations.Interface;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.FromJson.Factory;

public sealed class JsonExerciseImportFactory(
    ISystemUserProvider userService,
    ISeedJsonSource? source,
    IExerciseImportRelationResolver relationResolver,
    MovementSeedCatalog? movementCatalog = null,
    EquipmentSeedCatalog? equipmentCatalog = null)
    : BaseJsonImportFactory<Exercise, ExerciseImportJsonDto>(userService, source), IExerciseSeedFactory
{
    protected override EntityType Entity => EntityType.Exercise;

    public override EntityImportCandidate<Exercise> CreateImportCandidate(ImportExecutionOptions options, ExerciseImportJsonDto seedDto)
    {
        if (movementCatalog is not null)
        {
            return CreateImportCandidate(options, seedDto, movementCatalog, equipmentCatalog);
        }
        throw new NotSupportedException(
            "Exercise seeds require a movement catalog. Use CreateInitialData(...catalog).");
    }

    public override void Validate(ExerciseImportJsonDto seedDto)
    => ExerciseImportValidator.Validate(seedDto);

    public IReadOnlyList<EntityImportCandidate<Exercise>> CreateInitialData(
        SeedExecutionOptions options,
        MovementSeedCatalog catalog, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var seedDtos = LoadSeedDtos();

        return seedDtos
            .Select(seedDto => CreateImportCandidate(options, seedDto, catalog, equipment))
            .ToList();
    }

    private EntityImportCandidate<Exercise> CreateImportCandidate(
        ImportExecutionOptions options,
        ExerciseImportJsonDto seedDto,
        MovementSeedCatalog catalog, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seedDto);
        ArgumentNullException.ThrowIfNull(catalog);

        Validate(seedDto);

        var description = seedDto.Description is null
            ? Description.None()
            : seedDto.Description.ToDescription();

        var exercise = CreateExercise(
            options,
            seedDto,
            description);

        relationResolver.ApplyRelations(
            exercise,
            seedDto,
            catalog,
            options,
            GetActor(options),
            equipment);

        foreach (var alias in seedDto.Aliases ?? [])
        {
            exercise.AddAlias(alias);
        }

        return new EntityImportCandidate<Exercise>(
            SeedKeyGenerator.GenerateExerciseKey(exercise),
            exercise,
            options.ResolveAction(seedDto.Action));
    }
    
    private Exercise CreateExercise(
        ImportExecutionOptions options,
        ExerciseImportJsonDto seedDto,
        Description description)
    {
        var shouldUseSeedId =
            seedDto.Id.HasValue &&
            !options.IgnoreTopLevelIds;

        return seedDto.Origin switch
        {
            DataOrigin.BuiltIn when shouldUseSeedId => Exercise.NewBuiltInWithId(
                id: ExerciseId.FromGuid(seedDto.Id!.Value),
                name: seedDto.Name,
                description: description,
                createdBy: GetActor(options),
                visibilityScope: seedDto.VisibilityScope),

            DataOrigin.BuiltIn => Exercise.NewBuiltIn(
                name: seedDto.Name,
                description: description,
                createdBy: GetActor(options),
                visibilityScope: seedDto.VisibilityScope),

            DataOrigin.Imported => Exercise.NewImported(seedDto.Name, description, GetDestinationOwner(options, seedDto), seedDto.VisibilityScope, createdBy: GetActor(options)),
            DataOrigin.UserCreated => Exercise.NewUserCreated(seedDto.Name, description, GetDestinationOwner(options, seedDto), seedDto.VisibilityScope, createdBy: GetActor(options)),
            DataOrigin.CoachCreated => Exercise.NewCoachCreated(seedDto.Name, description, GetDestinationOwner(options, seedDto), seedDto.VisibilityScope, createdBy: GetActor(options)),
            _ => throw new InvalidOperationException("Unsupported data origin.")
        };
    }
}