using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.API.Mapper.Management;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Exercise;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons;
using PRLab.Infrastructure.DB.Seeding.FromJson.Relations;

namespace PRLab.Tests.InfrastructureTests;

public sealed class EquipmentConfigurationTests
{
    [Fact]
    public void ValidatesQuantityMeasurementAndFixedIntrinsicQuantity()
    {
        var dumbbell = EquipmentId.New();
        var fixedPair = EquipmentConfiguration.New(dumbbell, 2, isQuantityFixed: true);
        Assert.Equal(2, fixedPair.Apply(EquipmentConfiguration.New(dumbbell)).Quantity);
        Assert.Throws<ArgumentException>(() => fixedPair.Apply(EquipmentConfiguration.New(dumbbell, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => EquipmentConfiguration.New(dumbbell, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => EquipmentConfiguration.New(dumbbell, -1));
        Assert.ThrowsAny<ArgumentException>(() => EquipmentConfiguration.New(default));
        Assert.Equal(1, EquipmentConfiguration.New(dumbbell, 1).Quantity);
        Assert.Null(EquipmentConfiguration.New(dumbbell).Quantity);
        Assert.Throws<ArgumentException>(() =>
            EquipmentMeasurement.New(EquipmentConfigurationType.Height, 61, EquipmentMeasurementUnit.Degrees));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EquipmentMeasurement.New(EquipmentConfigurationType.Height, 0, EquipmentMeasurementUnit.Centimeters));
        Assert.Equal(Height(61), Height(61));
        var equipment = Equipment.NewBuiltIn("Box without settings", "Fixture");
        Assert.Throws<ArgumentException>(() =>
            EquipmentConfiguration.New(equipment.Id, measurement: Height(61)).ValidateFor(equipment));
    }

    [Fact]
    public void ReplacesAtomicallyAndKeepsStepIdentityAcrossEdits()
    {
        var exercise = Exercise.NewBuiltIn("Two movements", "Fixture");
        var movement = MovementId.New();
        var equipment = EquipmentId.New();
        var configuration = EquipmentConfiguration.New(equipment, 2);
        exercise.AddStep(movement, WorkTarget.ForReps(5), equipmentConfigurations: [configuration]);
        var first = Assert.Single(exercise.Steps);
        exercise.AddStep(movement, WorkTarget.ForReps(8), equipmentConfigurations: [configuration]);
        var second = exercise.Steps.Last();
        Assert.Throws<ArgumentException>(() => first.ReplaceEquipmentConfigurations([configuration, configuration]));
        Assert.Equal(configuration, Assert.Single(first.EquipmentConfigurations));

        exercise.Update(new ExerciseUpdate
        {
            Steps =
            [
                new() { Id = second.Id, MovementId = movement, Sequence = 1, Target = WorkTarget.ForReps(10) },
                new()
                {
                    Id = first.Id, MovementId = movement, Sequence = 2, Target = WorkTarget.ForReps(6),
                    EquipmentConfigurations = []
                }
            ]
        });

        Assert.Same(second, exercise.Steps.First());
        Assert.Same(first, exercise.Steps.Last());
        Assert.Equal(configuration, Assert.Single(second.EquipmentConfigurations));
        Assert.Empty(first.EquipmentConfigurations);
        exercise.AddStepEquipmentConfiguration(first.Id, configuration);
        exercise.ChangeStepEquipmentConfiguration(first.Id, EquipmentConfiguration.New(equipment, 1));
        Assert.Equal(1, Assert.Single(first.EquipmentConfigurations).Quantity);
        exercise.RemoveStepEquipmentConfiguration(first.Id, equipment);
        Assert.Empty(first.EquipmentConfigurations);
    }

    [Fact]
    public async Task RelationalExerciseAndJsonWorkoutConfigurationsRoundTripWithStableTargetAndEffectiveMerge()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var box = Equipment.NewBuiltIn("Plyometric Box", "Step platform",
            supportedConfigurationTypes: [EquipmentConfigurationType.Height]);
        var dumbbell = Equipment.NewBuiltIn("Dumbbell", "Weight");
        var belt = Equipment.NewBuiltIn("Weightlifting Belt", "Support");
        var user = User.Admin();
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.BodyWeight);
        var movement = Movement.NewBuiltIn("Step Up", category.Id, "Step up", WorkTargetType.Repetitions,
            MovementLaterality.Bilateral);
        movement.AddRequiredEquipmentOption(box.Id, "platform");
        var exercise = Exercise.NewBuiltIn("Step Up Fixture", "Two steps");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(5), equipmentConfigurations:
            [EquipmentConfiguration.New(box.Id, 1, Height(40))]);
        var firstId = Assert.Single(exercise.Steps).Id;
        exercise.AddStep(movement.Id, WorkTarget.ForReps(8));
        var secondId = exercise.Steps.Last().Id;
        db.AddRange(box, dumbbell, belt, category, movement, exercise, user);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var loaded = await db.Exercises.ForFullWrite().SingleAsync(item => item.Id == exercise.Id);
        var overrides = new EquipmentConfigurationOverride[]
        {
            new(EquipmentConfiguration.New(box.Id, measurement: Height(61), usage: EquipmentUsage.On), firstId),
            new(EquipmentConfiguration.New(dumbbell.Id, 1), firstId),
            new(EquipmentConfiguration.New(belt.Id))
        };
        var workout = Workout.NewBuiltIn("Equipment Fixture", "Fixture");
        var block = WorkoutBlock.NewBuiltIn("Equipment Block", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Equipment Segment", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, loaded, 1,
            WorkoutStepPrescription.New(WorkTarget.ForReps(16), equipmentConfigurationOverrides: overrides)));
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        db.Workouts.Add(workout);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.Workouts.ForFullRead().SingleAsync(item => item.Id == workout.Id);
        var storedStep = Assert.Single(Assert.Single(Assert.Single(stored.Blocks).WorkoutBlock.Segments).Steps);
        var storedOverrides = storedStep.Prescription!.EquipmentConfigurationOverrides;
        Assert.Equal(overrides, storedOverrides);
        var storedExercise = Assert.IsType<Exercise>(storedStep.Exercise);
        var view = ExerciseMapper.ToGetDTO(storedExercise);
        Assert.Equal(40, Assert.Single(view.Blocks.First().EquipmentConfigurations!).Measurement!.Value);
        var effective = ExerciseEquipmentResolver.Resolve(storedExercise, storedOverrides);
        Assert.Equal(belt.Id, Assert.Single(effective.ExerciseWide).EquipmentId);
        var first = Assert.Single(effective.Steps, step => step.ExerciseStepId == firstId);
        var boxConfiguration = Assert.Single(first.Configurations, item => item.EquipmentId == box.Id);
        Assert.Equal(1, boxConfiguration.Quantity);
        Assert.Equal(Height(61), boxConfiguration.Measurement);
        Assert.Equal(EquipmentUsage.On, boxConfiguration.Usage);
        Assert.Equal(1, Assert.Single(first.Configurations, item => item.EquipmentId == dumbbell.Id).Quantity);
        var second = Assert.Single(effective.Steps, step => step.ExerciseStepId == secondId);
        Assert.Null(Assert.Single(second.Configurations).Measurement);
        Assert.Equal(Height(40), Assert.Single(storedExercise.Steps.First().EquipmentConfigurations).Measurement);
        Assert.Throws<ArgumentException>(() => ExerciseEquipmentResolver.Resolve(storedExercise,
            [new EquipmentConfigurationOverride(EquipmentConfiguration.New(box.Id), ExerciseStepsId.New())]));

        var equipmentCatalog = new EquipmentSeedCatalog(new EntityCatalog<EquipmentId, Equipment>(
            [box, dumbbell, belt], item => item.Id, item => item.NameKey));
        var movementCatalog = CreateMovementCatalog(movement);
        var exportedExercise = ThroughJson(ExerciseSeedJsonDto.FromExercise(storedExercise));
        var importedExercise = Exercise.NewBuiltIn(storedExercise.Name, "Reimport fixture");
        new ExerciseSeedRelationResolver().ApplyRelations(importedExercise, exportedExercise, movementCatalog,
            SeedExecutionOptions.Default with { IgnoreTopLevelIds = true }, user, equipmentCatalog);
        Assert.Equal(storedExercise.Steps.First().EquipmentConfigurations, importedExercise.Steps.First().EquipmentConfigurations);
        Assert.NotEqual(firstId, importedExercise.Steps.First().Id);

        var exportedWorkout = ThroughJson(WorkoutSeedJsonDto.FromWorkout(stored));
        var importedWorkout = Workout.NewBuiltIn("Imported fixture", "Fixture");
        var exerciseCatalog = new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>(
            [importedExercise], item => item.Id, item => item.NameKey));
        new WorkoutSeedRelationResolver().ApplyRelations(importedWorkout, exportedWorkout, exerciseCatalog,
            SeedExecutionOptions.Default with { IgnoreTopLevelIds = true, IgnoreReferenceIds = true },
            user, equipmentCatalog);
        var importedStep = Assert.Single(Assert.Single(Assert.Single(importedWorkout.Blocks).WorkoutBlock.Segments).Steps);
        var importedOverrides = importedStep.Prescription!.EquipmentConfigurationOverrides;
        Assert.Equal(importedExercise.Steps.First().Id, importedOverrides[0].ExerciseStepId);
        Assert.Equal(Height(61), importedOverrides[0].Configuration.Measurement);

        var editing = await db.Exercises.ForFullWrite().SingleAsync(item => item.Id == exercise.Id);
        editing.ChangeStepEquipmentConfiguration(firstId, EquipmentConfiguration.New(box.Id, 2, Height(50)));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        editing = await db.Exercises.ForFullWrite().SingleAsync(item => item.Id == exercise.Id);
        Assert.Equal(Height(50), Assert.Single(editing.Steps.First().EquipmentConfigurations).Measurement);
        editing.RemoveStepEquipmentConfiguration(firstId, box.Id);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var cleared = await db.Exercises.ForFullRead().SingleAsync(item => item.Id == exercise.Id);
        Assert.Empty(cleared.Steps.First().EquipmentConfigurations);

        var repository = new ExerciseRepository(db);
        var tracked = await db.Exercises.ForFullWrite().SingleAsync(item => item.Id == exercise.Id);
        tracked.RemoveStep(firstId);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => repository.UpdateAsync(tracked, default));
        Assert.Contains("targeted by a workout equipment override", error.Message);
    }

    [Fact]
    public async Task RequiredAlternativesRemainUnresolvedUntilOneIsSelected()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var dumbbell = Equipment.NewBuiltIn("Dumbbell", "Weight");
        var kettlebell = Equipment.NewBuiltIn("Kettlebell", "Weight");
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Press", category.Id, "Press", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        movement.AddRequiredEquipmentOption(dumbbell.Id, "weight");
        movement.AddRequiredEquipmentOption(kettlebell.Id, "weight");
        var exercise = Exercise.NewBuiltIn("Generic Press", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(8));
        db.AddRange(dumbbell, kettlebell, category, movement, exercise);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var loaded = await db.Exercises.ForFullRead().SingleAsync(item => item.Id == exercise.Id);
        var intrinsic = Assert.Single(ExerciseEquipmentResolver.Resolve(loaded).Steps);
        Assert.Empty(intrinsic.Configurations);
        Assert.Equal(2, Assert.Single(intrinsic.UnresolvedRequiredGroups).Count);
        var target = Assert.Single(loaded.Steps).Id;
        var selection = new EquipmentConfigurationOverride(EquipmentConfiguration.New(dumbbell.Id, 2), target);
        var effective = Assert.Single(ExerciseEquipmentResolver.Resolve(loaded, [selection]).Steps);
        Assert.Empty(effective.UnresolvedRequiredGroups);
        Assert.Equal(2, Assert.Single(effective.Configurations).Quantity);
        Assert.Throws<ArgumentException>(() => ExerciseEquipmentResolver.Resolve(loaded,
            [selection, new EquipmentConfigurationOverride(EquipmentConfiguration.New(kettlebell.Id), target)]));
    }

    private static EquipmentMeasurement Height(decimal value) =>
        EquipmentMeasurement.New(EquipmentConfigurationType.Height, value, EquipmentMeasurementUnit.Centimeters);

    private static T ThroughJson<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;

    private static MovementSeedCatalog CreateMovementCatalog(Movement movement) =>
        new(new EntityCatalog<MovementId, Movement>([movement], item => item.Id, item => item.NameKey));
}
