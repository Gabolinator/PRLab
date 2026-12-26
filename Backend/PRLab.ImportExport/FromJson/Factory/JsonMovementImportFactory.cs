using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Movement;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Movement; 
using PRLab.ImportExport.FromJson.Relations.Interface;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.FromJson.Factory;

public sealed class JsonMovementImportFactory(
    ISystemUserProvider userService,
    ISeedJsonSource? source,
    IMovementImportRelationResolver relationResolver,
    MovementSeedCatalogs? catalogs = null)
    : BaseJsonImportFactory<Movement, MovementImportJsonDto>(userService, source),
        IMovementSeedFactory, IMovementVariantSeedFactory
{
    protected override EntityType Entity => EntityType.Movement;

    public override EntityImportCandidate<Movement> CreateImportCandidate(ImportExecutionOptions options, MovementImportJsonDto seedDto)
    {
        if (catalogs is not null)
        {
            Validate(seedDto);
            return CreateImportCandidate(options, seedDto, catalogs);
        }

        throw new NotSupportedException(
            "Movement seeds require equipment, muscle, and movement category catalogs. Use CreateInitialData(...catalogs).");
    }

    public override void Validate(MovementImportJsonDto seedDto)
        => MovementImportValidator.Validate(seedDto);
    
    public IReadOnlyList<EntityImportCandidate<Movement>> CreateInitialData(
        SeedExecutionOptions options,
        MovementSeedCatalogs catalogs)
    {
        var seedDtos = LoadSeedDtos();
        foreach (var seedDto in seedDtos)
        {
            Validate(seedDto);
        }

        ValidatePositionIdentifiers(seedDtos);

        return seedDtos
            .Select(seedDto => CreateImportCandidate(options, seedDto, catalogs))
            .ToList();
    }

    private static void ValidatePositionIdentifiers(IEnumerable<MovementImportJsonDto> seedDtos)
    {
        var owners = new Dictionary<Guid, string>();
        foreach (var movement in seedDtos)
        {
            foreach (var position in movement.ExecutionPositions)
            {
                if (!owners.TryAdd(position.Id, movement.Name))
                {
                    throw new InvalidOperationException(
                        $"Execution position '{position.Name}' on '{movement.Name}' reuses an ID from '{owners[position.Id]}'.");
                }
            }
        }
    }
    
    
    private static MovementCategory ResolveMovementCategory(
        ImportExecutionOptions options,
        EntityReferenceJsonDto reference,
        MovementCategorySeedCatalog movementCategoryCatalog,
        string movementName)
    {
        return movementCategoryCatalog.ResolveReference(reference.Id is { } id ? MovementCategoryId.FromGuid(id) : null,
            reference.NameKey, reference.Name, options.IgnoreReferenceIds);
    }

    private EntityImportCandidate<Movement> CreateImportCandidate(
        ImportExecutionOptions options,
        MovementImportJsonDto seedDto,
        MovementSeedCatalogs catalogs)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seedDto);
        ArgumentNullException.ThrowIfNull(catalogs);

        var movementCategory = ResolveMovementCategory(
            options,
            seedDto.Category,
            catalogs.MovementCategory,
            seedDto.Name);

        var description = seedDto.Description is null
            ? Description.None()
            : seedDto.Description.ToDescription();

        var shouldUseSeedId =
            seedDto.Id.HasValue &&
            !options.IgnoreTopLevelIds;

        var movement = seedDto.Origin switch
        {
            DataOrigin.BuiltIn => shouldUseSeedId
            ? Movement.NewBuiltInWithId(
                id: MovementId.FromGuid(seedDto.Id!.Value),
                name: seedDto.Name,
                movementCategory: movementCategory,
                description: description,
                defaultWorkTargetType: seedDto.DefaultWorkTargetType,
                laterality: seedDto.Laterality,
                technique: seedDto.Technique,
                allowedWorkTargetTypes: seedDto.AllowedWorkTargetTypes,
                createdBy: GetActor(options),
                visibilityScope: seedDto.VisibilityScope)
            : Movement.NewBuiltIn(
                name: seedDto.Name,
                movementCategory: movementCategory,
                description: description,
                defaultWorkTargetType: seedDto.DefaultWorkTargetType,
                laterality: seedDto.Laterality,
                technique: seedDto.Technique,
                allowedWorkTargetTypes: seedDto.AllowedWorkTargetTypes,
                createdBy: GetActor(options),
                visibilityScope: seedDto.VisibilityScope),
            DataOrigin.Imported => Movement.NewImported(seedDto.Name, movementCategory, description, GetDestinationOwner(options, seedDto), seedDto.DefaultWorkTargetType, seedDto.Laterality, seedDto.AllowedWorkTargetTypes, seedDto.VisibilityScope, seedDto.Technique, createdBy: GetActor(options)),
            DataOrigin.UserCreated => Movement.NewUserCreated(seedDto.Name, movementCategory, description, GetDestinationOwner(options, seedDto), seedDto.DefaultWorkTargetType, seedDto.Laterality, seedDto.AllowedWorkTargetTypes, seedDto.VisibilityScope, seedDto.Technique, createdBy: GetActor(options)),
            DataOrigin.CoachCreated => Movement.NewCoachCreated(seedDto.Name, movementCategory, description, GetDestinationOwner(options, seedDto), seedDto.DefaultWorkTargetType, seedDto.Laterality, seedDto.AllowedWorkTargetTypes, seedDto.VisibilityScope, seedDto.Technique, createdBy: GetActor(options)),
            _ => throw new InvalidOperationException("Unsupported data origin.")
        };

        movement.SetAllowedLoadTargetTypes(seedDto.AllowedLoadTargetTypes ?? [], GetActor(options));
        foreach (var position in seedDto.ExecutionPositions)
        {
            movement.AddExecutionPosition(
                MovementExecutionPositionId.FromGuid(position.Id),
                position.Name,
                position.PositionType,
                position.SupportsPause,
                position.SupportsIsometricHold,
                GetActor(options));
        }

        foreach (var entry in seedDto.DefaultExecutionPositions)
        {
            movement.SetDefaultExecutionPosition(entry.Intent, MovementExecutionPositionId.FromGuid(entry.PositionId), GetActor(options));
        }

        relationResolver.ApplyRelations(
            movement,
            seedDto,
            catalogs,
            GetActor(options),
            options,
            includeVariant: false);

        foreach (var alias in seedDto.Aliases ?? [])
        {
            movement.AddAlias(alias);
        }

        return new EntityImportCandidate<Movement>(
            SeedKeyGenerator.GenerateMovementKey(movement),
            movement,
            options.ResolveAction(seedDto.Action));
    }

    public IReadOnlyList<SeedRelationItem<MovementId>> CreateVariantInitialData(
        SeedExecutionOptions options,
        MovementSeedCatalog movementCatalog)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(movementCatalog);

        var seedDtos = LoadSeedDtos();

        var relations = new List<SeedRelationItem<MovementId>>();

        foreach (var seedDto in seedDtos)
        {
            if (seedDto.VariantOf is null)
            {
                continue;
            }

            var sourceMovement = ResolveMovementFromSeedDto(
                options,
                seedDto,
                movementCatalog);

            var parentMovement = ResolveMovementReference(
                options,
                seedDto.VariantOf,
                movementCatalog);

            relations.Add(
                new SeedRelationItem<MovementId>(
                    sourceMovement.Id,
                    parentMovement.Id,
                    ImportOperation.CreateIfMissing));
        }

        ValidateVariantRelationships(movementCatalog, relations);
        return relations;
    }

    internal static void ValidateVariantRelationships(
        MovementSeedCatalog catalog,
        IReadOnlyList<SeedRelationItem<MovementId>> relations)
    {
        var parents = catalog.GetAll().ToDictionary(movement => movement.Id, movement => movement.VariantOfId);
        foreach (var relation in relations)
        {
            parents[relation.SourceId] = relation.TargetId;
        }

        ValidateVariantRelationships(parents, relations.Select(relation => relation.SourceId));
    }

    internal static void ValidateVariantRelationships(
        IReadOnlyDictionary<MovementId, MovementId?> parents,
        IEnumerable<MovementId> sources)
    {
        foreach (var source in sources)
        {
            var visited = new HashSet<MovementId> { source };
            var next = parents.GetValueOrDefault(source);
            while (next is { } id)
            {
                if (!visited.Add(id))
                {
                    throw new InvalidOperationException($"Movement variant '{source}' creates a cycle.");
                }
                next = parents.GetValueOrDefault(id);
            }
        }
    }

    private static Movement ResolveMovementFromSeedDto(
        ImportExecutionOptions options,
        MovementImportJsonDto seedDto,
        MovementSeedCatalog movementCatalog)
    {
        if (seedDto.Id.HasValue && !options.IgnoreTopLevelIds)
        {
            return movementCatalog.GetRequiredById(
                MovementId.FromGuid(seedDto.Id.Value));
        }

        if (!string.IsNullOrWhiteSpace(seedDto.NameKey))
        {
            return movementCatalog.GetRequiredByNameKey(seedDto.NameKey);
        }

        if (!string.IsNullOrWhiteSpace(seedDto.Name))
        {
            return movementCatalog.GetRequiredByName(seedDto.Name);
        }

        throw new InvalidOperationException(
            "Movement seed must provide Id, NameKey, or Name.");
    }

    internal static Movement ResolveMovementReference(
        ImportExecutionOptions options,
        EntityReferenceJsonDto reference,
        MovementSeedCatalog movementCatalog)
    {
        return movementCatalog.ResolveReference(reference.Id is { } id ? MovementId.FromGuid(id) : null,
            reference.NameKey, reference.Name, options.IgnoreReferenceIds);
    }
}
