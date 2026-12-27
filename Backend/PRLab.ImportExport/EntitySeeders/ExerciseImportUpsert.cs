using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Update;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.DB.Repositories.Entity;

namespace PRLab.ImportExport.EntitySeeders;

internal static class ExerciseImportUpsert
{
    public static Task<Exercise?> FindExistingAsync(PRLabPgDBContext db, Exercise entity, bool track, CancellationToken ct) =>
        (track ? db.Exercises.ForFullWrite() : db.Exercises.ForFullRead()).WithAliases()
            .FirstOrDefaultAsync(existing => existing.NameKey == entity.NameKey, ct);

    public static EntityImportStatus DetermineAndApply(EntityImportCandidate<Exercise> item, Exercise? existing, MovementSeedCatalog movements, Func<User> seedUser)
    {
        if (item.Action == ImportOperation.Ignore)
        {
            return EntityImportStatus.Ignored;
        }
        if (existing is null)
        {
            return EntityImportStatus.Create;
        }
        if (item.Action == ImportOperation.CreateIfMissing)
        {
            return EntityImportStatus.Ignored;
        }

        var user = seedUser();
        var seedUpdate = ExerciseUpdate.FromExercise(item.Entity, null, user, preserveStepIdentities: false);
        var projection = ProjectSteps(existing, seedUpdate, movements);
        var stepsChanged = !SameSteps(existing, projection);
        var description = seedUpdate.Description!;
        var changed = existing.Update(new ExerciseUpdate
        {
            Name = seedUpdate.Name,
            Description = existing.Description.WouldChangeContent(description.Content, description.Language) ? description : null,
            Steps = stepsChanged ? seedUpdate.Steps : null,
            UpdatedBy = user
        }, movements.GetRequiredById);
        changed |= SeedAliases.AddMissing(existing.Aliases.Select(relation => relation.Alias),
            item.Entity.Aliases.Select(relation => relation.Alias), existing.AddAlias);
        return changed ? EntityImportStatus.Update : EntityImportStatus.Unchanged;
    }

    public static async Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<Exercise> item, Exercise? existing,
        MovementSeedCatalog movements, Func<User> seedUser, CancellationToken ct)
    {
        var status = DetermineAndApply(item, existing, movements, seedUser);
        if (status == EntityImportStatus.Create)
        {
            await db.Exercises.AddAsync(item.Entity, ct);
        }
        if (status is EntityImportStatus.Create or EntityImportStatus.Update)
        {
            await ValidateReferencesAsync(db, existing ?? item.Entity, ct);
        }
        return status;
    }

    public static async Task ValidateReferencesAsync(PRLabPgDBContext db, Exercise exercise, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        await EquipmentConfigurationReferences.ValidateRemovedExerciseStepsAsync(db, exercise, ct);
        await EquipmentConfigurationReferences.ValidateExerciseAsync(db, exercise, ct);
        await ExerciseRepository.LoadMissingStepMovementsAsync(db, exercise, ct);
        await EquipmentConfigurationReferences.ValidateWorkoutOverridesForExerciseAsync(db, exercise, ct);
    }

    private static Exercise ProjectSteps(Exercise existing, ExerciseUpdate update, MovementSeedCatalog movements)
    {
        // Run the domain's matching and omission rules on an independent aggregate, never a shallow record copy.
        var projection = Exercise.NewBuiltIn(existing.Name, existing.Description.Copy());
        foreach (var step in existing.Steps.OrderBy(step => step.Sequence))
        {
            projection.AddStep(ExerciseSteps.New(projection.Id, step.MovementId, step.Sequence, step.Target,
                step.LoadTarget, step.RestBetweenReps, step.TransitionAfterStep, step.ExecutionDetails,
                step.EquipmentConfigurations, step.Id, step.Movement ?? movements.GetRequiredById(step.MovementId),
                step.AssistanceConfigurations, step.SideExecution, measurementTargets: step.MeasurementTargets), atSequence: step.Sequence);
        }
        projection.Update(new ExerciseUpdate { Steps = update.Steps }, movements.GetRequiredById);
        return projection;
    }

    private static bool SameSteps(Exercise before, Exercise after) =>
        before.Steps.Count == after.Steps.Count && before.Steps.OrderBy(step => step.Sequence)
            .Zip(after.Steps.OrderBy(step => step.Sequence)).All(pair => SameStep(pair.First, pair.Second));

    private static bool SameStep(ExerciseSteps before, ExerciseSteps after) =>
        before.Sequence == after.Sequence && before.MovementId == after.MovementId && before.Target == after.Target && before.SideExecution == after.SideExecution &&
        before.MeasurementTargets.SequenceEqual(after.MeasurementTargets) &&
        before.LoadTarget == after.LoadTarget && before.RestBetweenReps == after.RestBetweenReps &&
        before.TransitionAfterStep == after.TransitionAfterStep && before.ExecutionDetails == after.ExecutionDetails &&
        before.EquipmentConfigurations.OrderBy(configuration => configuration.EquipmentId.Value)
            .SequenceEqual(after.EquipmentConfigurations.OrderBy(configuration => configuration.EquipmentId.Value)) &&
        before.AssistanceConfigurations.SequenceEqual(after.AssistanceConfigurations);
}
