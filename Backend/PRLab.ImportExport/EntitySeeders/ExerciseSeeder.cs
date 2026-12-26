using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Exercise;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using PRLab.Common.Logging;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

public class ExerciseSeeder(
    PRLabPgDBContext db,
    ISystemUserProvider userService,
    IExerciseSeedFactory seedFactory,
    IAppLogger logger) : EntitySeederBase(db, logger)
{
    public override string Name => "DevelopmentExerciseSeed";

    public override string Version => "1.4.0";

    public override EntityType EntityType => EntityType.Exercise;

    public override User SeedUser => userService.GetSystemAdminUser("Seed");

    protected override async Task<IReadOnlyList<SeedChange>> SeedEntityAsync(SeedExecutionOptions options, CancellationToken ct)
    {
        var movementCatalog = await SeedCatalogBuilder.CreateMovementCatalog(db, ct);

        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        options = options with { LoadReferences = new LoadReferenceCatalogs(await SeedCatalogBuilder.CreateExerciseCatalog(db, ct), movementCatalog) };
        var exerciseSeedItems = seedFactory.CreateInitialData(options, movementCatalog, equipment);

        var changes = new List<SeedChange>();

        foreach (var exerciseSeedItem in exerciseSeedItems)
        {
            var result = await ApplyExerciseSeedItem(exerciseSeedItem, movementCatalog, ct);

            if (result.change is not null)
            {
                changes.Add(result.change);
            }
        }

        await db.SaveChangesAsync(ct);

        return changes;
    }

    private async Task<(Exercise? entity, SeedChange? change)> ApplyExerciseSeedItem(
        EntityImportCandidate<Exercise> exerciseSeedItem,
        MovementSeedCatalog movementCatalog,
        CancellationToken ct)
    {
        if (exerciseSeedItem.Action == ImportOperation.Ignore)
        {
            return (null, null);
        }

        var seedExercise = exerciseSeedItem.Entity;

        var existingExercise = await db.Exercises
            .ForFullWrite()
            .WithAliases()
            .FirstOrDefaultAsync(
                exercise => exercise.NameKey == seedExercise.NameKey,
                ct);

        ValidateSeedOperation(exerciseSeedItem.Action, existingExercise is not null, exerciseSeedItem.Key);

        if (existingExercise is null)
        {
            await db.Exercises.AddAsync(seedExercise, ct);

            logger.Log($"Seeded - {EntityType} : {seedExercise.NameKey}");

            return (
                seedExercise,
                new SeedChange(
                    seedExercise.NameKey,
                    SeedChangeType.Created));
        }

        if (exerciseSeedItem.Action == ImportOperation.CreateIfMissing)
        {
            return (existingExercise, null);
        }

        logger.Log($"Seeder Updating - {EntityType} : {seedExercise.NameKey}");

        var hasChanged = existingExercise.Update(
            ExerciseUpdate.FromExercise(
                seedExercise,
                (LocalizationHelper.Language?) null,
                SeedUser,
                preserveStepIdentities: false),
            movementCatalog.GetRequiredById);

        await PRLab.Infrastructure.DB.Repositories.Entity.EquipmentConfigurationReferences
            .ValidateRemovedExerciseStepsAsync(db, existingExercise, ct);
        await PRLab.Infrastructure.DB.Repositories.Entity.EquipmentConfigurationReferences
            .ValidateExerciseAsync(db, existingExercise, ct);
        await PRLab.Infrastructure.DB.Repositories.Entity.ExerciseRepository.LoadMissingStepMovementsAsync(db, existingExercise, ct);
        await PRLab.Infrastructure.DB.Repositories.Entity.EquipmentConfigurationReferences
            .ValidateWorkoutOverridesForExerciseAsync(db, existingExercise, ct);

        var aliasesChanged = SeedAliases.AddMissing(
            existingExercise.Aliases.Select(relation => relation.Alias),
            seedExercise.Aliases.Select(relation => relation.Alias),
            existingExercise.AddAlias);

        return hasChanged || aliasesChanged
            ? (
                existingExercise,
                new SeedChange(
                    seedExercise.NameKey,
                    SeedChangeType.Updated))
            : (existingExercise, null);
    }
}
