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

public sealed class JsonMovementSeedFactory(
    ISystemUserProvider userService,
    ISeedJsonSource source,
    IMovementSeedRelationResolver relationResolver,
    MovementSeedCatalogs? catalogs = null)
    : BaseJsonSeedFactory<Movement, MovementSeedJsonDto>(userService, source),
        IMovementSeedFactory, IMovementVariantSeedFactory
{
    protected override EntityType Entity => EntityType.Movement;

    public override SeedItem<Movement> ToSeedItem(SeedExecutionOptions options, MovementSeedJsonDto seedDto)
    {
        if (catalogs is not null)
        {
            Validate(seedDto);
            return ToSeedItem(options, seedDto, catalogs);
        }

        throw new NotSupportedException(
            "Movement seeds require equipment, muscle, and movement category catalogs. Use CreateInitialData(...catalogs).");
    }

    public override void Validate(MovementSeedJsonDto seedDto)
        => MovementSeedValidator.Validate(seedDto);
    
    public IReadOnlyList<SeedItem<Movement>> CreateInitialData(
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
            .Select(seedDto => ToSeedItem(options, seedDto, catalogs))
            .ToList();
    }

    private static void ValidatePositionIdentifiers(IEnumerable<MovementSeedJsonDto> seedDtos)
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
        SeedExecutionOptions options,
        SeedEntityReferenceJsonDto reference,
        MovementCategorySeedCatalog movementCategoryCatalog,
        string movementName)
    {
        if (reference.Id.HasValue && !options.IgnoreReferenceIds)
        {
            return movementCategoryCatalog.GetRequiredById(
                MovementCategoryId.FromGuid(reference.Id.Value));
        }

        if (!string.IsNullOrWhiteSpace(reference.NameKey))
        {
            return movementCategoryCatalog.GetRequiredByNameKey(reference.NameKey);
        }

        if (!string.IsNullOrWhiteSpace(reference.Name))
        {
            return movementCategoryCatalog.GetRequiredByName(reference.Name);
        }

        throw new InvalidOperationException(
            $"Movement seed '{movementName}' must provide a category Id, NameKey, or Name.");
    }

    private SeedItem<Movement> ToSeedItem(
        SeedExecutionOptions options,
        MovementSeedJsonDto seedDto,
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

        var movement = shouldUseSeedId
            ? Movement.NewBuiltInWithId(
                id: MovementId.FromGuid(seedDto.Id!.Value),
                name: seedDto.Name,
                movementCategory: movementCategory,
                description: description,
                defaultWorkTargetType: seedDto.DefaultWorkTargetType,
                laterality: seedDto.Laterality,
                technique: seedDto.Technique,
                allowedWorkTargetTypes: seedDto.AllowedWorkTargetTypes,
                createdBy: SeedUser,
                visibilityScope: seedDto.VisibilityScope)
            : Movement.NewBuiltIn(
                name: seedDto.Name,
                movementCategory: movementCategory,
                description: description,
                defaultWorkTargetType: seedDto.DefaultWorkTargetType,
                laterality: seedDto.Laterality,
                technique: seedDto.Technique,
                allowedWorkTargetTypes: seedDto.AllowedWorkTargetTypes,
                createdBy: SeedUser,
                visibilityScope: seedDto.VisibilityScope);

        movement.SetAllowedLoadTargetTypes(seedDto.AllowedLoadTargetTypes ?? [], SeedUser);
        foreach (var position in seedDto.ExecutionPositions)
        {
            movement.AddExecutionPosition(
                MovementExecutionPositionId.FromGuid(position.Id),
                position.Name,
                position.PositionType,
                position.SupportsPause,
                position.SupportsIsometricHold,
                SeedUser);
        }

        foreach (var entry in seedDto.DefaultExecutionPositions)
        {
            movement.SetDefaultExecutionPosition(entry.Intent, MovementExecutionPositionId.FromGuid(entry.PositionId), SeedUser);
        }

        relationResolver.ApplyRelations(
            movement,
            seedDto,
            catalogs,
            SeedUser,
            options,
            includeVariant: false);

        foreach (var alias in seedDto.Aliases ?? [])
        {
            movement.AddAlias(alias);
        }

        return new SeedItem<Movement>(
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
                    SeedAction.CreateIfMissing));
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
        SeedExecutionOptions options,
        MovementSeedJsonDto seedDto,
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
        SeedExecutionOptions options,
        SeedEntityReferenceJsonDto reference,
        MovementSeedCatalog movementCatalog)
    {
        if (reference.Id.HasValue && !options.IgnoreReferenceIds)
        {
            return movementCatalog.GetRequiredById(
                MovementId.FromGuid(reference.Id.Value));
        }

        if (!string.IsNullOrWhiteSpace(reference.NameKey))
        {
            return movementCatalog.GetRequiredByNameKey(reference.NameKey);
        }

        if (!string.IsNullOrWhiteSpace(reference.Name))
        {
            return movementCatalog.GetRequiredByName(reference.Name);
        }

        throw new InvalidOperationException(
            "Movement variant reference must provide Id, NameKey, or Name.");
    }
}
