using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Movement;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Common.Logging;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

public class MovementSeeder(
    PRLabPgDBContext db,
    ISystemUserProvider userService,
    IMovementSeedFactory seedFactory,
    IAppLogger logger) : EntitySeederBase(db, logger)
{
    public override string Name => "DevelopmentMovementSeed";

    public override string Version => "1.5.0";

    public override EntityType EntityType => EntityType.Movement;

    public override User SeedUser => userService.GetSystemAdminUser("Seed");

    protected override async Task<IReadOnlyList<SeedChange>> SeedEntityAsync(SeedExecutionOptions options, CancellationToken ct)
    {
        var equipmentCatalog = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        var muscleCatalog = await SeedCatalogBuilder.CreateMuscleCatalog(db, ct);
        var movementCategoryCatalog = await SeedCatalogBuilder.CreateMovementCategoryCatalog(db, ct, track: true);
        var movementCatalog = await SeedCatalogBuilder.CreateMovementCatalog(db, ct);

        var movementSeedItems = seedFactory.CreateInitialData(
            options,
            new MovementSeedCatalogs(
                equipmentCatalog,
                muscleCatalog,
                movementCategoryCatalog,
                movementCatalog));

        var changes = new List<SeedChange>();

        foreach (var movementSeedItem in movementSeedItems)
        {
            var result = await ApplyMovementSeedItem(movementSeedItem, ct);

            if (result.change is not null)
            {
                changes.Add(result.change);
            }
        }

        await db.SaveChangesAsync(ct);

        movementCatalog = await SeedCatalogBuilder.CreateMovementCatalog(db, ct);

        if (seedFactory is IMovementVariantSeedFactory variantSeedFactory)
        {
            var variantRelations = 
                variantSeedFactory.CreateVariantInitialData(
                    options,
                movementCatalog);

            foreach (var variantRelation in variantRelations)
            {
                var change = await ApplyMovementVariantSeedItem(
                    variantRelation,
                    movementCatalog,
                    ct);

                if (change is not null)
                {
                    changes.Add(change);
                }
            }
        }

        return changes;
    }

    private async Task<SeedChange?> ApplyMovementVariantSeedItem(
        SeedRelationItem<MovementId> movementVariantSeedItem,
        MovementSeedCatalog movementCatalog,
        CancellationToken ct)
    {
        if (movementVariantSeedItem.Action == ImportOperation.Ignore)
        {
            return null;
        }

        var sourceMovement = await db.Movements
            .FirstOrDefaultAsync(
                movement => movement.Id == movementVariantSeedItem.SourceId,
                ct);

        var parentMovement = movementCatalog.GetRequiredById(
            movementVariantSeedItem.TargetId);

        if (sourceMovement is null)
        {
            throw new InvalidOperationException(
                $"Movement '{movementVariantSeedItem.SourceId.Value}' was not found.");
        }

        if (sourceMovement.VariantOfId == parentMovement.Id)
        {
            return null;
        }

        sourceMovement.MakeVariantOf(
            parentMovement.Id,
            SeedUser);

        return new SeedChange(
            $"{sourceMovement.NameKey}->variant-of->{parentMovement.NameKey}",
            SeedChangeType.Updated);
    }

    private async Task<(Movement? entity, SeedChange? change)> ApplyMovementSeedItem(
        EntityImportCandidate<Movement> movementSeedItem,
        CancellationToken ct)
    {
        if (movementSeedItem.Action == ImportOperation.Ignore)
        {
            return (null, null);
        }

        var seedMovement = movementSeedItem.Entity;

        var existingMovement = await db.Movements
            .ForFullWrite()
            .WithAliases()
            .FirstOrDefaultAsync(
                movement => movement.NameKey == seedMovement.NameKey,
                ct);

        ValidateSeedOperation(movementSeedItem.Action, existingMovement is not null, movementSeedItem.Key);

        if (existingMovement is null)
        {
            await db.Movements.AddAsync(seedMovement, ct);

            logger.Log($"Seeded - {EntityType} : {seedMovement.NameKey}");

            return (
                seedMovement,
                new SeedChange(
                    seedMovement.NameKey,
                    SeedChangeType.Created));
        }

        if (movementSeedItem.Action == ImportOperation.CreateIfMissing)
        {
            return (existingMovement, null);
        }

        logger.Log($"Seeder Updating - {EntityType} : {seedMovement.NameKey}");

        var hasChanged = existingMovement.Update(
            MovementUpdate.FromMovement(
                seedMovement,
                null,
                SeedUser,
                wasTechniqueProvided: seedMovement.Technique.HasValue));

        var aliasesChanged = SeedAliases.AddMissing(
            existingMovement.Aliases.Select(relation => relation.Alias),
            seedMovement.Aliases.Select(relation => relation.Alias),
            existingMovement.AddAlias);

        var positionsChanged = ApplyExecutionPositions(existingMovement, seedMovement, SeedUser);
        if (positionsChanged)
        {
            await MovementExecutionReferenceGuard.ValidateChangesAsync(db, existingMovement, ct);
        }

        await PRLab.Infrastructure.DB.Repositories.Entity.EquipmentConfigurationReferences
            .ValidateAssistanceForMovementAsync(db, existingMovement, ct);

        return hasChanged || aliasesChanged || positionsChanged
            ? (
                existingMovement,
                new SeedChange(
                    seedMovement.NameKey,
                    SeedChangeType.Updated))
            : (existingMovement, null);
    }

    internal static bool ApplyExecutionPositions(Movement movement, Movement seedMovement, User user)
    {
        var changed = false;
        var seedPositions = seedMovement.ExecutionPositions.ToDictionary(position => position.Id);
        var seedDefaults = seedMovement.DefaultExecutionPositions.ToDictionary(entry => entry.Intent);
        var removedDefaults = movement.DefaultExecutionPositions
            .Where(entry => !seedDefaults.ContainsKey(entry.Intent))
            .ToArray();
        foreach (var entry in removedDefaults)
        {
            changed |= movement.ClearDefaultExecutionPosition(entry.Intent, user);
        }

        var obsoletePositions =
            movement.ExecutionPositions
                .Where(position => !seedPositions.ContainsKey(position.Id))
                .ToArray();
        foreach (var position in obsoletePositions)
        {
            if (!movement.DefaultExecutionPositions.Any(entry => entry.PositionId == position.Id))
            {
                movement.RemoveExecutionPosition(position.Id, user);
                changed = true;
            }
        }

        // Enable new targets before moving defaults, then apply any capability removals.
        foreach (var entry in seedDefaults.Values)
        {
            var target = seedPositions[entry.PositionId];
            if (movement.GetExecutionPosition(target.Id) is not { } current)
            {
                changed |= ApplyExecutionPosition(movement, target, user);
            }
            else if (!current.Supports(entry.Intent))
            {
                changed |= movement.UpdateExecutionPosition(current.Id, current.Name, current.PositionType,
                    current.SupportsPause || target.SupportsPause,
                    current.SupportsIsometricHold || target.SupportsIsometricHold, user);
            }

            changed |= movement.SetDefaultExecutionPosition(entry.Intent, entry.PositionId, user);
        }

        foreach (var position in obsoletePositions.Where(position => movement.GetExecutionPosition(position.Id) is not null))
        {
            movement.RemoveExecutionPosition(position.Id, user);
            changed = true;
        }

        foreach (var position in seedPositions.Values)
        {
            changed |= ApplyExecutionPosition(movement, position, user);
        }

        return changed;
    }

    private static bool ApplyExecutionPosition(Movement movement, MovementExecutionPosition position, User user)
    {
        if (movement.GetExecutionPosition(position.Id) is not null)
        {
            return movement.UpdateExecutionPosition(
                position.Id, position.Name, position.PositionType, position.SupportsPause, position.SupportsIsometricHold, user);
        }

        movement.AddExecutionPosition(
            position.Id, position.Name, position.PositionType, position.SupportsPause, position.SupportsIsometricHold, user);
        return true;
    }
}
