using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Workout;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Update;
using PRLab.Common.Logging;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.EntitySeeders;

public class WorkoutSeeder(
    PRLabPgDBContext db,
    ISystemUserProvider userService,
    IWorkoutSeedFactory seedFactory,
    IAppLogger logger) : EntitySeederBase(db, logger)
{
    public override string Name => "DevelopmentWorkoutSeed";

    public override string Version => "1.1.0";

    public override EntityType EntityType => EntityType.Workout;

    public override User SeedUser => userService.GetSystemAdminUser("Seed");

    protected override async Task<IReadOnlyList<SeedChange>> SeedEntityAsync(SeedExecutionOptions options, CancellationToken ct)
    {
        var catalog = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct);
        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct);
        options = options with { LoadReferences = new LoadReferenceCatalogs(catalog, await SeedCatalogBuilder.CreateMovementCatalog(db, ct)) };
        var workoutSeedItems = seedFactory.CreateInitialData(options, catalog, equipment);

        var changes = new List<SeedChange>();

        foreach (var workoutSeedItem in workoutSeedItems)
        {
            var result = await ApplyWorkoutSeedItem(workoutSeedItem, options, ct);

            if (result.change is not null)
            {
                changes.Add(result.change);
            }
        }

        await db.SaveChangesAsync(ct);

        return changes;
    }

    private async Task<(Workout? entity, SeedChange? change)> ApplyWorkoutSeedItem(
        EntityImportCandidate<Workout> workoutSeedItem,
        SeedExecutionOptions options,
        CancellationToken ct)
    {
        if (workoutSeedItem.Action == ImportOperation.Ignore)
        {
            return (null, null);
        }

        var seedWorkout = workoutSeedItem.Entity;

        var matchingWorkouts = db.Workouts.ForFullWrite().Where(workout =>
            workout.Ownership.Origin == PRLab.Domain.Model.Value.Enum.System.DataOrigin.BuiltIn);
        var existingWorkout = options.IgnoreTopLevelIds ? null : await matchingWorkouts.SingleOrDefaultAsync(workout => workout.Id == seedWorkout.Id, ct);
        if (existingWorkout is null)
        {
            var matches = await matchingWorkouts.Where(workout => workout.NameKey == seedWorkout.NameKey).ToListAsync(ct);
            if (matches.Count > 1)
                throw new InvalidOperationException($"Built-in workout name '{seedWorkout.Name}' is ambiguous. Specify a stable seed identity.");
            existingWorkout = matches.SingleOrDefault();
        }

        ValidateSeedOperation(workoutSeedItem.Action, existingWorkout is not null, workoutSeedItem.Key);

        if (existingWorkout is null)
        {
            await db.Workouts.AddAsync(seedWorkout, ct);

            logger.Log($"Seeded - {EntityType} : {seedWorkout.NameKey}");

            return (
                seedWorkout,
                new SeedChange(
                    seedWorkout.NameKey,
                    SeedChangeType.Created));
        }

        if (workoutSeedItem.Action == ImportOperation.CreateIfMissing)
        {
            return (existingWorkout, null);
        }

        logger.Log($"Seeder Updating - {EntityType} : {seedWorkout.NameKey}");

        var hasChanged = existingWorkout.Update(
            WorkoutUpdate.FromWorkout(
                seedWorkout,
                SeedUser));
        return hasChanged
            ? (
                existingWorkout,
                new SeedChange(
                    seedWorkout.NameKey,
                    SeedChangeType.Updated))
            : (existingWorkout, null);
    }
}