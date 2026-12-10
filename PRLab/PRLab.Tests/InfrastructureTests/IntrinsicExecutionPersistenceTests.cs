using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Update;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Repositories.Entity;

namespace PRLab.Tests.InfrastructureTests;

public sealed class IntrinsicExecutionPersistenceTests
{
    [Fact]
    public async Task RoundTripsMultiplePositionsAndProtectsReferencedMovementCapabilities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Olympic lifts", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Power Snatch", category.Id, "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var low = movement.AddExecutionPosition("Below Knee", MovementPositionType.Intermediate, true, false);
        var high = movement.AddExecutionPosition("Above Knee", MovementPositionType.Intermediate, true, true);
        var details = RepExecutionDetails.New(
            eccentric: RepPhaseExecutionDetails.New(durationSeconds: 3),
            concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive),
            positionExecutions:
            [
                RepPositionExecutionDetails.New(low.Id, RepPositionExecutionIntent.Pause, 2),
                RepPositionExecutionDetails.New(high.Id, RepPositionExecutionIntent.IsometricHold, 3)
            ],
            intent: "Stay balanced");
        var exercise = Exercise.NewBuiltIn("Paused snatch", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(2), executionDetails: details, movement: movement);
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1));
        var stepId = exercise.Steps.First().Id;
        database.Db.AddRange(category, movement, exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var movements = new MovementRepository(database.Db);
        var trackedMovement = (await movements.GetTrackedByIdAsync(movement.Id, default))!;
        trackedMovement.UpdateExecutionPosition(high.Id, high.Name, high.PositionType, true, false);
        var capability = await Assert.ThrowsAsync<InvalidOperationException>(
            () => movements.UpdateAsync(trackedMovement, default));
        Assert.Contains("IsometricHold", capability.Message);
        database.Db.ChangeTracker.Clear();

        trackedMovement = (await movements.GetTrackedByIdAsync(movement.Id, default))!;
        trackedMovement.RemoveExecutionPosition(low.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => movements.UpdateAsync(trackedMovement, default));
        await Assert.ThrowsAsync<DbUpdateException>(() => database.Db.SaveChangesAsync());
        database.Db.ChangeTracker.Clear();

        var exercises = new ExerciseRepository(database.Db);
        var loaded = (await exercises.GetTrackedByIdAsync(exercise.Id, default))!;
        var step = loaded.Steps.First();
        Assert.Equal(stepId, step.Id);
        Assert.Equal(details, step.ExecutionDetails);
        Assert.True(loaded.Steps.Last().ExecutionDetails.IsEmpty());
        Assert.Equal(2, step.Movement.ExecutionPositions.Count);
        var replacement = RepExecutionDetails.New(positionExecutions:
            [RepPositionExecutionDetails.New(low.Id, RepPositionExecutionIntent.Pause, 4)]);
        var seed = Exercise.NewBuiltIn(loaded.Name, "Fixture");
        seed.AddStep(movement.Id, step.Target, executionDetails: replacement, movement: movement);
        seed.AddStep(movement.Id, loaded.Steps.Last().Target);
        loaded.Update(ExerciseUpdate.FromExercise(seed, null, User.Admin(), preserveStepIdentities: false), _ => movement);
        await exercises.UpdateAsync(loaded, default);
        database.Db.ChangeTracker.Clear();

        loaded = (await exercises.GetTrackedByIdAsync(exercise.Id, default))!;
        Assert.Equal(replacement, loaded.Steps.First().ExecutionDetails);
        Assert.Equal(stepId, loaded.Steps.First().Id);
        loaded.RemoveStepExecutionDetails(stepId);
        await exercises.UpdateAsync(loaded, default);
        database.Db.ChangeTracker.Clear();

        Assert.True((await exercises.GetByIdAsync(exercise.Id, default))!.Steps.First().ExecutionDetails.IsEmpty());
        trackedMovement = (await movements.GetTrackedByIdAsync(movement.Id, default))!;
        trackedMovement.RemoveExecutionPosition(low.Id);
        await movements.UpdateAsync(trackedMovement, default);
    }

    [Fact]
    public void PostgreSqlMapsPositionReferencesAndReusesDynamicColumnsOffline()
    {
        using var db = new PRLabPgDBContext(new DbContextOptionsBuilder<PRLabPgDBContext>().UseNpgsql().Options);
        var sql = db.Database.GenerateCreateScript();
        Assert.Contains("CREATE TABLE public.\"ExerciseStepPositionExecution\"", sql);
        Assert.Contains("REFERENCES public.\"MovementExecutionPosition\" (\"Id\") ON DELETE RESTRICT", sql);
        Assert.Contains("\"ExecutionDetails_EccentricSeconds\"", sql);
        Assert.DoesNotContain("\"ExecutionDetails_TopPauseSeconds\"", sql);
    }

    [Fact]
    public void RejectsUnloadedForeignAndUnsupportedPositions()
    {
        var movement = Movement.NewBuiltIn("Squat", MovementCategoryId.New(), "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var position = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, false);
        var other = Movement.NewBuiltIn("Press", MovementCategoryId.New(), "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var exercise = Exercise.NewBuiltIn("Training", "Fixture");

        var valid = RepExecutionDetails.New(positionExecutions:
            [RepPositionExecutionDetails.New(position.Id, RepPositionExecutionIntent.Pause, 2)]);
        var unsupported = RepExecutionDetails.New(positionExecutions:
            [RepPositionExecutionDetails.New(position.Id, RepPositionExecutionIntent.IsometricHold, 2)]);
        Assert.Throws<ArgumentException>(() => exercise.AddStep(movement.Id, WorkTarget.ForReps(1), executionDetails: valid));
        Assert.Throws<ArgumentException>(() => exercise.AddStep(other.Id, WorkTarget.ForReps(1), executionDetails: valid, movement: other));
        Assert.Throws<ArgumentException>(() => exercise.AddStep(movement.Id, WorkTarget.ForReps(1), executionDetails: unsupported, movement: movement));
        Assert.Empty(exercise.Steps);
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), executionDetails: valid, movement: movement);
        Assert.Equal(valid, Assert.Single(exercise.Steps).ExecutionDetails);
    }
}
