using System.Text.Json;
using FluentAssertions;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Formatting;
using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Formatting.Formatters.PlainText;
using PRLab.Infrastructure.DB.Repositories.Entity;

namespace PRLab.Tests.InfrastructureTests;

public sealed class ExerciseReseedingPrescriptionTests
{
    [Fact]
    public void ExerciseSeedExportAndImport_ShouldPreserveExpandedLoadTypesAndStepPrescriptions()
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var original = Exercise.NewBuiltIn("Squat exercise", "Fixture");
        var targets = new[]
        {
            LoadTarget.ResistanceBand(2, LoadUnit.Level),
            LoadTarget.MachineSetting(0),
            LoadTarget.RateOfPerceivedExertion(7.5m),
            LoadTarget.RepsInReserve(0),
            LoadTarget.PercentageOfOneRepMax(75, LoadReference.Named("Back squat")),
            LoadTarget.PercentageRepMax(80, LoadReference.Movement(movement.Id), 3)
        };
        foreach (var target in targets)
        {
            original.AddStep(movement.Id, WorkTarget.ForRepsPerSide(5), target,
                RestTarget.Range(10, 30), RestTarget.AsNeeded());
        }

        var seed = JsonSerializer.Deserialize<ExerciseImportJsonDto>(
            JsonSerializer.Serialize(ExerciseImportJsonDto.FromExercise(original)))!;
        var catalog = new MovementSeedCatalog(new EntityCatalog<MovementId, Movement>(
            [movement], item => item.Id, item => item.NameKey));
        var restored = Exercise.NewBuiltIn("Restored", "Fixture");
        new ExerciseImportRelationResolver().ApplyRelations(restored, seed, catalog, SeedExecutionOptions.Default, User.Admin());

        restored.Steps.Select(step => step.LoadTarget).Should().Equal(targets);
        restored.Steps.Should().OnlyContain(step => step.Target == WorkTarget.ForRepsPerSide(5)
            && step.RestBetweenReps == RestTarget.Range(10, 30)
            && step.TransitionAfterStep == RestTarget.AsNeeded());

        var block = WorkoutBlock.NewBuiltIn("Block", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Segment", 1, WorkIntent.Normal);
        foreach (var (target, index) in targets.Select((target, index) => (target, index)))
        {
            segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, restored, index + 1,
                WorkoutStepPrescription.New(loadTarget: target)));
        }
        block.AddSegment(segment);
        var workout = Workout.NewBuiltIn("Workout", "Fixture");
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));

        var formatted = new PlainTextWorkoutFormatter().FormatWorkout(workout);
        formatted.Should().Contain("resistance band level 2").And.Contain("machine setting level 0")
            .And.Contain("RPE 7.5").And.Contain("0 RIR").And.Contain("75% of 1RM");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExistingWorkoutWithoutAnEquipmentArrayAllowsExerciseReseeding(bool explicitJsonNull)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Conditioning", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Assault Bike", category.Id, "Fixture", WorkTargetType.Repetitions,
            MovementLaterality.Bilateral);
        var exercise = Exercise.NewBuiltIn("Assault Bike", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(10));
        var block = WorkoutBlock.NewBuiltIn("Conditioning", WorkoutBlockType.Conditioning);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Bike", 1, WorkIntent.Normal);
        var step = WorkoutBlockSegmentStep.NewExerciseStep(
            segment.Id, exercise, 1, WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(10)));
        segment.AddStep(step);
        block.AddSegment(segment);
        database.Db.AddRange(category, movement, exercise, block);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        if (explicitJsonNull)
        {
            await database.Db.Database.ExecuteSqlRawAsync(
                """
                UPDATE "WorkoutBlockSegmentStep"
                SET "Prescription" = json_set("Prescription", '$.EquipmentConfigurationOverrides', json('null'))
                """);
        }
        else
        {
            await database.Db.Database.ExecuteSqlRawAsync(
                """
                UPDATE "WorkoutBlockSegmentStep"
                SET "Prescription" = json_remove("Prescription", '$.EquipmentConfigurationOverrides')
                """);
        }

        var repository = new ExerciseRepository(database.Db);
        var existing = (await repository.GetTrackedByIdAsync(exercise.Id, default))!;
        var replacement = Exercise.NewBuiltIn("Assault Bike", "Updated seed description");
        replacement.AddStep(movement.Id, WorkTarget.ForReps(12));
        existing.Update(ExerciseUpdate.FromExercise(replacement, null, User.Admin(), preserveStepIdentities: false));

        // Run the same reference validation as ExerciseSeeder against the persisted workout.
        await EquipmentConfigurationReferences.ValidateRemovedExerciseStepsAsync(database.Db, existing, default);
        await EquipmentConfigurationReferences.ValidateExerciseAsync(database.Db, existing, default);
        await ExerciseRepository.LoadMissingStepMovementsAsync(database.Db, existing, default);
        await EquipmentConfigurationReferences.ValidateWorkoutOverridesForExerciseAsync(database.Db, existing, default);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var reloaded = await database.Db.Set<WorkoutBlockSegmentStep>().AsNoTracking().SingleAsync();
        Assert.Equal(WorkTarget.ForReps(10), reloaded.Prescription!.WorkTarget);
        Assert.Empty(reloaded.Prescription.EquipmentConfigurationOverrides);
        Assert.Empty(reloaded.Prescription.ExecutionOverrides);
        Assert.Empty(reloaded.Prescription.AssistanceOverrides);
        var updated = (await repository.GetByIdAsync(exercise.Id, default))!;
        Assert.Equal(WorkTarget.ForReps(12), Assert.Single(updated.Steps).Target);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReseedingValidatesPersistedAssistanceAgainstWorkoutEquipment(bool removeEquipment)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions,
            MovementLaterality.Unilateral);
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(10));
        var exerciseStepId = Assert.Single(exercise.Steps).Id;
        var box = Equipment.NewBuiltIn("Plyometric Box", "Fixture");
        var equipment = new EquipmentConfigurationOverride(EquipmentConfiguration.New(box.Id), exerciseStepId);
        var execution = new RepExecutionOverride(exerciseStepId, RepExecutionDetails.New(
            concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive)));
        var assistance = new WorkoutAssistanceOverride(exerciseStepId,
            [AssistanceConfiguration.New(AssistanceMechanism.SelfSupport, equipmentId: box.Id)]);
        var clearedAssistance = new WorkoutAssistanceOverride(exerciseStepId, []);
        var block = WorkoutBlock.NewBuiltIn("Strength", WorkoutBlockType.Strength);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Squat", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, WorkoutStepPrescription.New(
            equipmentConfigurationOverrides: [equipment], executionOverrides: [execution], assistanceOverrides: [assistance])));
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 2, WorkoutStepPrescription.New(
            assistanceOverrides: [clearedAssistance])));
        block.AddSegment(segment);
        database.Db.AddRange(category, movement, exercise, box, block);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        if (removeEquipment)
        {
            await database.Db.Database.ExecuteSqlRawAsync(
                """
                UPDATE "WorkoutBlockSegmentStep"
                SET "Prescription" = json_remove("Prescription", '$.EquipmentConfigurationOverrides')
                WHERE "Sequence" = 1
                """);
        }

        var existing = (await new ExerciseRepository(database.Db).GetTrackedByIdAsync(exercise.Id, default))!;
        var reloaded = await database.Db.Set<WorkoutBlockSegmentStep>().AsNoTracking()
            .OrderBy(step => step.Sequence)
            .ToListAsync();
        var persisted = reloaded[0].Prescription!;
        Assert.Equal(execution, Assert.Single(persisted.ExecutionOverrides));
        Assert.Equal(assistance, Assert.Single(persisted.AssistanceOverrides));
        Assert.Equal(clearedAssistance, Assert.Single(reloaded[1].Prescription!.AssistanceOverrides));

        if (removeEquipment)
        {
            Assert.Empty(persisted.EquipmentConfigurationOverrides);
            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                EquipmentConfigurationReferences.ValidateWorkoutOverridesForExerciseAsync(database.Db, existing, default));
            Assert.Contains("absent from the effective equipment", exception.Message);
        }
        else
        {
            Assert.Equal(equipment, Assert.Single(persisted.EquipmentConfigurationOverrides));
            await EquipmentConfigurationReferences.ValidateWorkoutOverridesForExerciseAsync(database.Db, existing, default);
        }
    }
}
