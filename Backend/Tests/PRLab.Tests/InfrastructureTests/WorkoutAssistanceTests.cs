using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Policies;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Exercise;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons;
using PRLab.Infrastructure.DB.Seeding.FromJson.Relations;
using PRLab.Tests.WorkoutImport;

namespace PRLab.Tests.InfrastructureTests;

public sealed class WorkoutAssistanceTests
{
    [Fact]
    public void ValidatesMechanismsEquipmentAndEffectFlags()
    {
        var equipmentId = EquipmentId.New();
        Assert.Equal(AssistanceEffect.None, AssistanceConfiguration.New(AssistanceMechanism.SelfSupport).Effect);
        var combined = AssistanceEffect.Stability | AssistanceEffect.ForceReduction;
        Assert.Equal(combined, AssistanceConfiguration.New(AssistanceMechanism.Equipment, combined, equipmentId).Effect);
        Assert.Throws<ArgumentException>(() => AssistanceConfiguration.New(AssistanceMechanism.Equipment));
        Assert.Throws<ArgumentException>(() => AssistanceConfiguration.New(AssistanceMechanism.Partner, equipmentId: equipmentId));
        Assert.Throws<ArgumentException>(() => AssistanceConfiguration.New(AssistanceMechanism.SelfSupport, equipmentId: default(EquipmentId)));
        Assert.Throws<ArgumentOutOfRangeException>(() => AssistanceConfiguration.New((AssistanceMechanism)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => AssistanceConfiguration.New(AssistanceMechanism.Partner, (AssistanceEffect)4));
    }

    [Fact]
    public void InheritsReplacesOrClearsOnlyTheTargetStep()
    {
        var (_, movement, exercise, box, intrinsic) = CreateFixture();
        var target = Assert.Single(exercise.Steps);
        var partner = AssistanceConfiguration.New(AssistanceMechanism.Partner, AssistanceEffect.ForceReduction);
        var self = AssistanceConfiguration.New(AssistanceMechanism.SelfSupport);
        exercise.AddStep(movement.Id, WorkTarget.ForReps(3), assistanceConfigurations: [partner]);
        var other = exercise.Steps.Single(item => item.Id != target.Id);

        Assert.Equal(intrinsic, Assert.Single(ExerciseAssistanceResolver.Resolve(exercise)[target.Id]));
        var replacement = new WorkoutAssistanceOverride(target.Id, [partner, self]);
        Assert.Equal(new[] { self, partner }, ExerciseAssistanceResolver.Resolve(exercise, [replacement])[target.Id]);
        var effective = ExerciseAssistanceResolver.Resolve(exercise, [new WorkoutAssistanceOverride(target.Id, [])]);
        Assert.Empty(effective[target.Id]);
        Assert.Equal(partner, Assert.Single(effective[other.Id]));
        Assert.Equal(intrinsic, Assert.Single(target.AssistanceConfigurations));
        Assert.Equal(MovementTechnique.Strict, movement.Technique);

        var untargeted = new WorkoutAssistanceOverride(ExerciseStepsId.New(), []);
        Assert.Throws<ArgumentException>(() => ExerciseAssistanceResolver.Resolve(exercise, [untargeted]));
        Assert.Throws<ArgumentException>(() => WorkoutStepPrescription.New(assistanceOverrides: [replacement, replacement]));
        var equipmentBased = AssistanceConfiguration.New(AssistanceMechanism.Equipment, equipmentId: box.Id);
        Assert.Throws<ArgumentException>(() => ExerciseAssistanceResolver.Resolve(exercise,
            [new WorkoutAssistanceOverride(other.Id, [equipmentBased])]));
        var equipmentOverride = new EquipmentConfigurationOverride(EquipmentConfiguration.New(box.Id), other.Id);
        Assert.Equal(equipmentBased, Assert.Single(ExerciseAssistanceResolver.Resolve(exercise,
            [new WorkoutAssistanceOverride(other.Id, [equipmentBased])], [equipmentOverride])[other.Id]));
    }

    [Fact]
    public async Task PersistsIntrinsicAndWorkoutConfigurationsIncludingExplicitClear()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (category, movement, exercise, box, intrinsic) = CreateFixture();
        var workout = CreateWorkout(exercise);
        database.Db.AddRange(category, movement, exercise, box, workout);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var loadedExercise = (await new ExerciseRepository(database.Db).GetByIdAsync(exercise.Id, default))!;
        var exerciseStep = Assert.Single(loadedExercise.Steps);
        Assert.Equal(intrinsic, Assert.Single(exerciseStep.AssistanceConfigurations));
        Assert.True(loadedExercise.HasTechnique(MovementTechnique.Strict));
        var loadedWorkout = (await new WorkoutRepository(database.Db).GetByIdAsync(workout.Id, default))!;
        var steps = GetSteps(loadedWorkout);
        Assert.Empty(steps[0].Prescription!.AssistanceOverrides);
        Assert.Empty(Assert.Single(steps[1].Prescription!.AssistanceOverrides).Configurations);
        Assert.Equal(intrinsic, Assert.Single(Assert.Single(steps[2].Prescription!.AssistanceOverrides).Configurations));

        var trackedExercise = (await new ExerciseRepository(database.Db).GetTrackedByIdAsync(exercise.Id, default))!;
        var trackedStep = Assert.Single(trackedExercise.Steps);
        trackedStep.RemoveEquipmentConfiguration(box.Id);
        await Assert.ThrowsAsync<ArgumentException>(() => new ExerciseRepository(database.Db).UpdateAsync(trackedExercise, default));
    }

    [Fact]
    public async Task RejectsRemovingInheritedEquipmentStillReferencedByWorkoutAssistance()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (category, movement, exercise, box, _) = CreateFixture();
        var workout = CreateWorkout(exercise);
        database.Db.AddRange(category, movement, exercise, box, workout);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var repository = new ExerciseRepository(database.Db);
        var tracked = (await repository.GetTrackedByIdAsync(exercise.Id, default))!;
        var step = Assert.Single(tracked.Steps);
        tracked.Update(new ExerciseUpdate
        {
            Steps =
            [
                new()
                {
                    Id = step.Id,
                    MovementId = step.MovementId,
                    Sequence = step.Sequence,
                    Target = step.Target,
                    EquipmentConfigurations = [],
                    AssistanceConfigurations = []
                }
            ]
        });

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => repository.UpdateAsync(tracked, default));
        Assert.Contains("absent from the effective equipment", exception.Message);
    }

    [Fact]
    public void RoundTripsAssistanceThroughExistingApiAndSeedContracts()
    {
        var (_, _, exercise, box, intrinsic) = CreateFixture();
        var step = Assert.Single(exercise.Steps);
        var workout = CreateWorkout(exercise);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var exercisePayload = JsonSerializer.Deserialize<ExerciseStepPostDTO>(JsonSerializer.Serialize(new ExerciseStepPostDTO
        {
            MovementId = step.MovementId,
            Sequence = 1,
            Target = new WorkTargetPostDTO { Value = 1, TargetType = WorkTargetType.Repetitions },
            AssistanceConfigurations = [intrinsic]
        }, options), options);
        Assert.Equal(intrinsic, Assert.Single(exercisePayload!.AssistanceConfigurations!));

        var original = GetSteps(workout);
        foreach (var originalStep in original)
        {
            var payload = JsonSerializer.Deserialize<WorkoutBlockSegmentStepPostDTO>(
                JsonSerializer.Serialize(new WorkoutBlockSegmentStepPostDTO
                {
                    ExerciseId = exercise.Id,
                    StepKind = WorkoutStepKind.Exercise,
                    Sequence = originalStep.Sequence,
                    Prescription = originalStep.Prescription
                }, options), options);
            Assert.Equal(originalStep.Prescription, payload!.Prescription);
        }

        var catalogs = WorkoutImportTestCatalogs.Create([exercise], [box]);
        var exportedStep = ExerciseStepsSeedJsonDto.FromExerciseStep(step, catalogs.Equipment);
        var importedStep = JsonSerializer.Deserialize<ExerciseStepsSeedJsonDto>(JsonSerializer.Serialize(exportedStep))!;
        Assert.Equal(intrinsic, Assert.Single(importedStep.AssistanceConfigurations!).ToDomain(catalogs.Equipment));

        var seed = WorkoutSeedJsonDto.FromWorkout(workout, catalogs.Equipment);
        var dto = JsonSerializer.Deserialize<WorkoutSeedJsonDto>(JsonSerializer.Serialize(seed))!;
        var imported = Workout.NewBuiltIn("Reimported", "Fixture");
        new WorkoutSeedRelationResolver().ApplyRelations(imported, dto, catalogs.Exercises,
            SeedExecutionOptions.FullReseed, User.Admin(), catalogs.Equipment);
        Assert.Equal(original.Select(item => item.Prescription), GetSteps(imported).Select(item => item.Prescription));
    }

    [Fact]
    public void ForcedExerciseSeedPreservesMissingAssistanceAndAppliesAnExplicitClear()
    {
        var (_, movement, exercise, box, intrinsic) = CreateFixture();
        var catalog = new MovementSeedCatalog(
            new EntityCatalog<MovementId, Movement>([movement], item => item.Id, item => item.NameKey));
        var equipment = WorkoutImportTestCatalogs.Create(equipment: [box]).Equipment;
        var initial = Assert.Single(exercise.Steps);
        var seed = ExerciseSeedJsonDto.FromExercise(exercise, equipment);
        var exported = Assert.Single(seed.Steps);
        var stepSeed = exported with
        {
            Movement = new() { Id = movement.Id.Value, NameKey = movement.NameKey }
        };
        ApplySeed(stepSeed with { AssistanceConfigurations = null });
        Assert.Equal(intrinsic, Assert.Single(Assert.Single(exercise.Steps).AssistanceConfigurations));
        ApplySeed(stepSeed with { AssistanceConfigurations = [] });
        var cleared = Assert.Single(exercise.Steps);
        Assert.Empty(cleared.AssistanceConfigurations);
        Assert.Equal(initial.Id, cleared.Id);

        void ApplySeed(ExerciseStepsSeedJsonDto step)
        {
            var replacement = Exercise.NewBuiltIn(exercise.Name, "Fixture");
            var options = SeedExecutionOptions.FullReseed;
            var user = User.Admin();
            new ExerciseSeedRelationResolver().ApplyRelations(replacement, seed with { Steps = [step] },
                catalog, options, user, equipment);
            exercise.Update(ExerciseUpdate.FromExercise(replacement, null, user, preserveStepIdentities: false),
                catalog.GetRequiredById);
        }
    }

    [Fact]
    public void PostgreSqlUsesRestrictiveAssistanceReferencesWithoutConnecting()
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>().UseNpgsql().Options;
        using var db = new PRLabPgDBContext(options);
        var schema = db.Database.GenerateCreateScript();
        Assert.Contains("CREATE TABLE public.\"ExerciseStepAssistance\"", schema);
        Assert.Contains("CREATE TABLE public.\"WorkoutStepAssistanceOverride\"", schema);
        Assert.Contains("CREATE TABLE public.\"WorkoutStepAssistance\"", schema);
        var mappings = db.Model.GetEntityTypes().Where(item => item.GetTableName() is
            "ExerciseStepAssistance" or "WorkoutStepAssistance" or "WorkoutStepAssistanceOverride");
        Assert.All(mappings, mapping => Assert.Contains(mapping.GetForeignKeys(), key => key.DeleteBehavior == DeleteBehavior.Restrict));
    }

    private static (MovementCategory Category, Movement Movement, Exercise Exercise, Equipment Box, AssistanceConfiguration Assistance)
        CreateFixture()
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions,
            MovementLaterality.Unilateral, technique: MovementTechnique.Strict);
        var box = Equipment.NewBuiltIn("Plyometric Box", "Fixture");
        var assistance = AssistanceConfiguration.New(AssistanceMechanism.SelfSupport, equipmentId: box.Id, instructions: "Elbow on box");
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), movement: movement,
            equipmentConfigurations: [EquipmentConfiguration.New(box.Id)], assistanceConfigurations: [assistance]);
        return (category, movement, exercise, box, assistance);
    }

    private static Workout CreateWorkout(Exercise exercise)
    {
        var step = Assert.Single(exercise.Steps);
        var workout = Workout.NewBuiltIn("Assistance", "Fixture");
        var block = WorkoutBlock.NewBuiltIn("Strength", WorkoutBlockType.Strength);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Squats", 1, WorkIntent.Normal);
        WorkoutAssistanceOverride[][] overrides =
        [
            [],
            [new WorkoutAssistanceOverride(step.Id, [])],
            [new WorkoutAssistanceOverride(step.Id, step.AssistanceConfigurations)]
        ];
        for (var index = 0; index < overrides.Length; index++)
        {
            var prescription = WorkoutStepPrescription.New(WorkTarget.ForReps(5), assistanceOverrides: overrides[index]);
            segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, index + 1, prescription));
        }

        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        return workout;
    }

    private static IReadOnlyList<WorkoutBlockSegmentStep> GetSteps(Workout workout) =>
        Assert.Single(Assert.Single(workout.Blocks).WorkoutBlock.Segments).Steps.OrderBy(step => step.Sequence).ToArray();
}
