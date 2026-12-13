using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription;

namespace PRLab.Tests.InfrastructureTests;

public sealed class WorkoutExecutionOverrideTests
{
    [Fact]
    public async Task AppliesCompleteReplacementsAndInheritsUnrelatedIntrinsicExecution()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (category, movement, exercise) = CreateExercise();
        database.Db.AddRange(category, movement, exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        exercise = (await new ExerciseRepository(database.Db).GetByIdAsync(exercise.Id, default))!;
        var step = Assert.Single(exercise.Steps);
        var bottom = movement.ExecutionPositions.Single(position => position.Name == "Bottom");
        var replacement = RepPositionExecutionDetails.New(bottom.Id, RepPositionExecutionIntent.Pause, 1);
        var details = RepExecutionDetails.New(concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive),
            positionExecutions: [replacement]);
        var executionOverride = new RepExecutionOverride(step.Id, details);
        var effective = ExerciseExecutionResolver.Resolve(step, executionOverride);

        Assert.Equal(step.ExecutionDetails.Eccentric, effective.Eccentric);
        Assert.Equal("Keep balance", effective.Intent);
        Assert.Equal(RepPhaseExecutionIntent.Explosive, effective.Concentric?.Intent);
        Assert.Contains(replacement, effective.PositionExecutions);
        Assert.Contains(effective.PositionExecutions, item => item.Intent == RepPositionExecutionIntent.IsometricHold);
        Assert.Contains(step.ExecutionDetails.PositionExecutions, item => item.PositionId == bottom.Id && item.DurationSeconds == 2);
        Assert.Throws<ArgumentException>(() => WorkoutStepPrescription.New(executionOverrides: [executionOverride, executionOverride]));
        Assert.Throws<ArgumentException>(() => new RepExecutionOverride(step.Id, RepExecutionDetails.Empty()));
    }

    [Fact]
    public void WorkoutApiPrescriptionAndSeedRoundTripExecutionDetails()
    {
        var (_, movement, exercise) = CreateExercise();
        var step = Assert.Single(exercise.Steps);
        var details = RepExecutionDetails.New(
            concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive),
            positionExecutions: [RepPositionExecutionDetails.New(
                movement.DefaultPausePositionId!.Value, RepPositionExecutionIntent.Pause, 1)],
            intent: "Control the transition");
        var original = WorkoutStepPrescription.New(
            WorkTarget.ForReps(5), executionOverrides: [new RepExecutionOverride(step.Id, details)]);
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var input = new WorkoutBlockSegmentStepPostDTO
        {
            StepKind = WorkoutStepKind.Exercise,
            Sequence = 1,
            Prescription = original
        };
        var payload = JsonSerializer.Deserialize<WorkoutBlockSegmentStepPostDTO>(
            JsonSerializer.Serialize(input, jsonOptions), jsonOptions);
        Assert.Equal(original, payload!.Prescription);

        var dto = WorkoutStepPrescriptionSeedJsonDto.FromPrescription(original, exercise);
        var seed = JsonSerializer.Deserialize<WorkoutStepPrescriptionSeedJsonDto>(JsonSerializer.Serialize(dto));
        var saved = Assert.Single(seed!.ExecutionOverrides!);
        Assert.Equal(step.Sequence, saved.ExerciseStepSequence);
        Assert.Equal(details, saved.ExecutionDetails.ToDomain());
    }

    [Fact]
    public async Task PersistsOverridesAlongsideJsonPrescriptionAndGuardsPositionCapabilities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (category, movement, exercise) = CreateExercise();
        var target = Assert.Single(exercise.Steps);
        var bottom = movement.DefaultPausePosition!;
        var standing = movement.ExecutionPositions.Single(position => position.Name == "Standing");
        var executionOverride = new RepExecutionOverride(target.Id, RepExecutionDetails.New(
            concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive),
            positionExecutions: [RepPositionExecutionDetails.New(standing.Id, RepPositionExecutionIntent.Pause, 1)]));
        var prescription = WorkoutStepPrescription.New(WorkTarget.ForReps(5), executionOverrides: [executionOverride]);
        var block = WorkoutBlock.NewBuiltIn("Strength", WorkoutBlockType.Strength);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Squats", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise.Id, 1, prescription));
        block.AddSegment(segment);
        database.Db.AddRange(category, movement, exercise, block);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var storedBlock = await database.Db.WorkoutBlocks.AsNoTracking()
            .Include(item => item.Segments)
            .ThenInclude(item => item.Steps)
            .SingleAsync(item => item.Id == block.Id);
        var stored = Assert.Single(Assert.Single(storedBlock.Segments).Steps);
        Assert.Equal(prescription, stored.Prescription);
        Assert.Contains(bottom.Id, target.ExecutionDetails.PositionExecutions.Select(item => item.PositionId));

        var repository = new MovementRepository(database.Db);
        var tracked = (await repository.GetTrackedByIdAsync(movement.Id, default))!;
        tracked.UpdateExecutionPosition(standing.Id, standing.Name, standing.PositionType, false, true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.UpdateAsync(tracked, default));
    }

    [Fact]
    public void PostgreSqlDefinesRestrictiveReferencesWithoutConnecting()
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>().UseNpgsql().Options;
        using var database = new PRLabPgDBContext(options);
        var model = database.Model;
        var execution = Assert.Single(model.GetEntityTypes(), item => item.GetTableName() == "WorkoutStepExecutionOverride" &&
            item.ClrType == typeof(RepExecutionOverride));
        var position = Assert.Single(model.GetEntityTypes(), item => item.GetTableName() == "WorkoutStepPositionExecution");
        Assert.Contains(execution.GetForeignKeys(), key => key.PrincipalEntityType.ClrType.Name == "ExerciseSteps" &&
            key.DeleteBehavior == DeleteBehavior.Restrict);
        Assert.Contains(position.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(MovementExecutionPosition) &&
            key.DeleteBehavior == DeleteBehavior.Restrict);
        Assert.Contains("CREATE TABLE public.\"WorkoutStepExecutionOverride\"", database.Database.GenerateCreateScript());
    }

    private static (MovementCategory Category, Movement Movement, Exercise Exercise) CreateExercise()
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        var standing = movement.AddExecutionPosition("Standing", MovementPositionType.End, true, true);
        movement.SetDefaultPausePosition(bottom.Id);
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), movement: movement,
            executionDetails: RepExecutionDetails.New(
                eccentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Controlled, 2),
                positionExecutions:
                [
                    RepPositionExecutionDetails.New(bottom.Id, RepPositionExecutionIntent.Pause, 2),
                    RepPositionExecutionDetails.New(standing.Id, RepPositionExecutionIntent.IsometricHold, 3)
                ],
                intent: "Keep balance"));
        return (category, movement, exercise);
    }
}
