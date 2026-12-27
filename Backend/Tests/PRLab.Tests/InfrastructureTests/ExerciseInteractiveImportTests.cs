using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.Import;
using PRLab.ImportExport.FromJson;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class ExerciseInteractiveImportTests
{
    [Fact]
    public async Task NestedPrescriptionsRoundTripAndUnchangedImportDoesNotTouchAuditOrDependencies()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (movement, equipment) = await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var position = movement.ExecutionPositions.Single();
        var seed = Seed("Tempo squat") with
        {
            Aliases = ["Paused squat"], Description = new() { Content = "Same description" },
            Steps = [Step() with
            {
                Id = Guid.NewGuid(), Target = new() { Value = 5, TargetType = WorkTargetType.Repetitions, Scope = WorkTargetScope.PerSide },
                SideExecution = LateralityExecution.Alternating,
                LoadTarget = new() { Type = LoadTargetType.ExternalLoad, Value = 20, Unit = LoadUnit.Kilogram },
                RestBetweenReps = new() { Policy = RestPolicy.Range, MinimumSeconds = 2, MaximumSeconds = 5 },
                TransitionAfterStep = new() { Policy = RestPolicy.AsNeeded },
                EquipmentConfigurations = [new() { EquipmentId = equipment.Id.Value, Quantity = 1, IsQuantityFixed = true }],
                AssistanceConfigurations = [new(AssistanceMechanism.SelfSupport, AssistanceEffect.Stability, equipment.Id.Value, "Use support")],
                ExecutionDetails = new()
                {
                    Eccentric = new(null, 3), Concentric = new(RepPhaseExecutionIntent.Explosive, null), Intent = "Stay balanced",
                    PositionExecutions = [new(position.Id.Value, RepPositionExecutionIntent.Pause, 2)]
                }
            }]
        };
        var json = Serialize(seed);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Create);
        (await database.Db.Exercises.CountAsync()).Should().Be(0);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview));
        result.Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Exercises.ForFullRead().WithAliases().SingleAsync();
        var audit = saved.Audit;
        saved.Steps.Single().Id.Value.Should().NotBe(seed.Steps.Single().Id!.Value);
        saved.Steps.Single().ExecutionDetails.Intent.Should().Be("Stay balanced");
        saved.Steps.Single().SideExecution.Should().Be(LateralityExecution.Alternating);
        saved.Steps.Single().EquipmentConfigurations.Should().ContainSingle();
        saved.Steps.Single().AssistanceConfigurations.Should().ContainSingle();
        var catalog = new EquipmentSeedCatalog(new EntityCatalog<EquipmentId, Equipment>([equipment], item => item.Id, item => item.NameKey));
        var exported = ExerciseImportJsonDto.FromExercise(saved, catalog) with { Action = ImportOperation.CreateOrUpdate };
        exported.Steps.Single().SideExecution.Should().Be(LateralityExecution.Alternating);
        var roundTripJson = Serialize(exported);
        var same = await importer.PreviewAsync(roundTripJson, SeedExecutionOptions.Default);
        same.Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        same.Items.Single().ChangedFields.Should().BeEmpty();
        (await importer.ExecuteAsync(roundTripJson, SeedExecutionOptions.Default, Ids(same))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Audit.Should().Be(audit);
        (await database.Db.Movements.ForFullRead().SingleAsync()).Audit.Should().Be(movement.Audit);
        (await database.Db.Equipments.ForFullRead().SingleAsync()).Audit.Should().Be(equipment.Audit);
    }

    [Fact]
    public async Task NestedUpdatesPreserveMatchingIdsAndReturnActualNewStepIds()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var original = Serialize(Seed("Selected"), Seed("Unselected"));
        (await importer.ExecuteAsync(original, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(original, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var first = await database.Db.Exercises.ForFullRead().SingleAsync(entity => entity.Name == "Selected");
        var originalId = first.Steps.Single().Id;
        var json = Serialize(Seed("Selected") with { Steps = [Step() with { Target = new() { Value = 12, TargetType = WorkTargetType.Repetitions } }, Step() with { Sequence = 2 }] },
            Seed("Unselected") with { Description = new() { Content = "Do not change" } });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items[0].ChangedFields.Should().Contain("Steps");
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[0].ItemId]);
        result.Committed.Should().BeTrue();
        result.Items[1].Status.Should().Be(EntityImportStatus.NotSelected);
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Exercises.ForFullRead().SingleAsync(entity => entity.Name == "Selected");
        saved.Steps.OrderBy(step => step.Sequence).First().Id.Should().Be(originalId);
        saved.Steps.OrderBy(step => step.Sequence).First().Target.Value.Should().Be(12);
        result.Items[0].Resolved!.Entity.Steps.Select(step => step.Id).Should().Equal(saved.Steps.OrderBy(step => step.Sequence).Select(step => (Guid?)step.Id.Value));
        (await database.Db.Exercises.ForFullRead().SingleAsync(entity => entity.Name == "Unselected")).Description.GetContent().Should().NotBe("Do not change");
    }

    [Theory]
    [InlineData(ImportOperation.Ignore)]
    [InlineData(ImportOperation.CreateIfMissing)]
    public async Task EffectiveActionsGateNestedChangesAndModesPreserveIdentity(ImportOperation action)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var original = Serialize(Seed("Existing"));
        (await importer.ExecuteAsync(original, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(original, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        var changed = Seed("Existing") with { Action = action, Steps = [Step() with { Target = new() { Value = 25, TargetType = WorkTargetType.Repetitions } }] };
        var json = Serialize(changed);
        var respect = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        respect.Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(respect))).Committed.Should().BeTrue();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Single().Target.Value.Should().Be(5);
        var forced = new SeedExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate };
        var preview = await importer.PreviewAsync(json, forced);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.ExecuteAsync(json, forced, Ids(preview))).Committed.Should().BeTrue();
        var fullJson = Serialize(changed with { Id = Guid.NewGuid() });
        (await importer.PreviewAsync(fullJson, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        var full = await importer.PreviewAsync(fullJson, SeedExecutionOptions.FullReseed);
        full.Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        (await importer.ExecuteAsync(fullJson, SeedExecutionOptions.FullReseed, Ids(full))).Committed.Should().BeTrue();
    }

    [Fact]
    public async Task MissingDependenciesInvalidPrescriptionsAndDeletedReferencesRejectWithoutWrites()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (movement, _) = await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Missing") with { Steps = [Step() with { Movement = new() { Name = "Missing" } }] },
            Seed("Invalid") with { Steps = [Step() with { Target = new() { TargetType = WorkTargetType.Repetitions, Value = -1 } }] },
            Seed("Invalid position") with { Steps = [Step() with { ExecutionDetails = new() { PositionExecutions = [new(Guid.NewGuid(), RepPositionExecutionIntent.Pause, 2)] } }] }, Seed("Valid"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Take(3).Should().OnlyContain(item => item.Status == EntityImportStatus.Invalid);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[3].ItemId])).Committed.Should().BeTrue();
        var later = Serialize(Seed("Later"));
        var beforeDeletion = await importer.PreviewAsync(later, SeedExecutionOptions.Default);
        ((PRLab.Domain.Model.Interface.IAudited)movement).MarkDeleted();
        await database.Db.SaveChangesAsync();
        (await importer.ExecuteAsync(later, SeedExecutionOptions.Default, Ids(beforeDeletion))).Committed.Should().BeFalse();
        (await database.Db.Exercises.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task OmittedConfigurationsPreserveAndEmptyCollectionsClear()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (_, equipment) = await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var initial = Serialize(Seed("Configured") with { Steps = [Step() with
        {
            EquipmentConfigurations = [new() { EquipmentId = equipment.Id.Value, Quantity = 1 }],
            AssistanceConfigurations = [new(AssistanceMechanism.Partner, AssistanceEffect.Stability)]
        }] });
        (await importer.ExecuteAsync(initial, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(initial, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        var omitted = Serialize(Seed("Configured"));
        (await importer.PreviewAsync(omitted, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        var cleared = Serialize(Seed("Configured") with { Steps = [Step() with { EquipmentConfigurations = [], AssistanceConfigurations = [] }] });
        var preview = await importer.PreviewAsync(cleared, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.ExecuteAsync(cleared, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var step = (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Single();
        step.EquipmentConfigurations.Should().BeEmpty();
        step.AssistanceConfigurations.Should().BeEmpty();
    }

    [Fact]
    public async Task WorkoutOverridesProtectRemovedStepIdentitiesDuringPreview()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Compound") with { Steps = [Step(), Step() with { Sequence = 2 }] });
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(json, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        var exercise = await database.Db.Exercises.ForFullWrite().SingleAsync();
        var removedId = exercise.Steps.OrderBy(step => step.Sequence).Last().Id;
        var block = WorkoutBlock.NewBuiltIn("Block", WorkoutBlockType.Strength);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Segment", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, WorkoutStepPrescription.New(
            executionOverrides: [new RepExecutionOverride(removedId, RepExecutionDetails.New(intent: "Preserve step"))])));
        block.AddSegment(segment);
        database.Db.Add(block);
        await database.Db.SaveChangesAsync();
        var reduced = Serialize(Seed("Compound"));
        var preview = await importer.PreviewAsync(reduced, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
        (await importer.ExecuteAsync(reduced, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("[{\"Name\":\"Invalid\",\"Steps\":null}]")]
    [InlineData("[{\"Name\":\"Invalid\",\"Steps\":[null]}]")]
    [InlineData("[{\"Name\":\"Invalid\",\"Steps\":[{\"Target\":null}]}]")]
    public async Task NullNestedValuesAreInvalid(string json)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        (await CreateImporter(database).PreviewAsync(ImportDocumentFixture.WrapDataEntries<ExerciseImportJsonDto>(json), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Invalid);
    }

    [Fact]
    public async Task NewStepSourceIdsAreRegeneratedForGeneralImportsAndFullReseed()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var id = Guid.NewGuid();
        var first = Seed("First") with { Steps = [Step() with { Id = id }] };
        var second = Seed("Second") with { Steps = [Step() with { Id = id }] };
        (await importer.PreviewAsync(Serialize(first, second), SeedExecutionOptions.Default)).Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Create);
        var initial = Serialize(first);
        (await importer.ExecuteAsync(initial, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(initial, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        var json = Serialize(second);
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Create);
        var full = await importer.PreviewAsync(json, SeedExecutionOptions.FullReseed);
        full.Items.Single().Status.Should().Be(EntityImportStatus.Create);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.FullReseed, Ids(full))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Exercises.ForFullRead().SingleAsync(entity => entity.Name == "Second")).Steps.Single().Id.Value.Should().NotBe(id);
    }

    [Fact]
    public async Task UpdatesKeepOwnershipVisibilityAndUseExistingReferencePrecedence()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (movement, _) = await AddDependenciesAsync(database);
        var owner = User.New("Owner");
        var existing = Exercise.NewUserCreated("Owned", "Original", owner, VisibilityScope.Private);
        existing.AddStep(movement.Id, WorkTarget.ForReps(5));
        database.Db.AddRange(owner, existing);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Owned") with { Id = existing.Id.Value, Description = new() { Content = "Changed" } });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Exercises.ForFullRead().SingleAsync();
        saved.Ownership.Should().Be(existing.Ownership);
        saved.Visibility.Should().Be(existing.Visibility);
        var badId = Serialize(Seed("Reference") with { Steps = [Step() with { Movement = new() { Id = Guid.NewGuid(), Name = "Squat" } }] });
        (await importer.PreviewAsync(badId, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Create);
        (await importer.PreviewAsync(badId, SeedExecutionOptions.FullReseed)).Items.Single().Status.Should().Be(EntityImportStatus.Create);
    }

    [Fact]
    public async Task SideExecutionPreservesOnOmissionAndClearsOnExplicitNull()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var seed = Seed("Alternating squat") with
        {
            Steps = [Step() with { SideExecution = LateralityExecution.Alternating }]
        };
        var json = Serialize(seed);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();

        var movement = await database.Db.Movements.SingleAsync();
        movement.ChangeLaterality(MovementLaterality.Bilateral);
        var updateMovement = () => new PRLab.Infrastructure.DB.Repositories.Entity.MovementRepository(database.Db).UpdateAsync(movement, default);
        await updateMovement.Should().ThrowAsync<InvalidOperationException>();
        database.Db.ChangeTracker.Clear();

        var omitted = Serialize(Seed(seed.Name));
        omitted.Should().NotContain("sideExecution");
        preview = await importer.PreviewAsync(omitted, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(omitted, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Single().SideExecution.Should().Be(LateralityExecution.Alternating);

        var cleared = Serialize(seed with { Steps = [Step() with { SideExecution = null }] });
        cleared.Should().Contain("\"sideExecution\": null");
        preview = await importer.PreviewAsync(cleared, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(cleared, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Single().SideExecution.Should().BeNull();
    }

    [Fact]
    public async Task MeasurementTargetsPreserveOnOmissionAndClearOnEmpty()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var target = MeasurementTarget.New(MeasurementType.CyclingCadence, 50);
        var seed = Seed("Cadence exercise") with { Steps = [Step() with { MeasurementTargets = [PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription.MeasurementTargetImportJsonDto.FromTarget(target)!] }] };
        var json = Serialize(seed);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();

        var omitted = Serialize(Seed(seed.Name));
        omitted.Should().NotContain("measurementTargets");
        preview = await importer.PreviewAsync(omitted, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(omitted, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Single().MeasurementTargets.Should().Equal(target);

        var cleared = Serialize(seed with { Steps = [Step() with { MeasurementTargets = [] }] });
        cleared.Should().Contain("\"measurementTargets\": []");
        preview = await importer.PreviewAsync(cleared, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(cleared, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Exercises.ForFullRead().SingleAsync()).Steps.Single().MeasurementTargets.Should().BeEmpty();
    }

    [Fact]
    public async Task WorkoutRepositoryRejectsIncompatibleInheritedSideExecutionForIdOnlySteps()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (movement, _) = await AddDependenciesAsync(database);
        var exercise = Exercise.NewBuiltIn("Alternating squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(20), movement: movement,
            sideExecution: LateralityExecution.Alternating);
        database.Db.Add(exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var workout = Workout.NewBuiltIn("Workout", "Fixture");
        var block = WorkoutBlock.NewBuiltIn("Block", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Segment", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise.Id, 1,
            WorkoutStepPrescription.New(workTarget: WorkTarget.ForRepsLeft(20))));
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));

        var create = () => new PRLab.Infrastructure.DB.Repositories.Entity.WorkoutRepository(database.Db)
            .CreateAsync(workout, default);
        await create.Should().ThrowAsync<ArgumentException>();
        (await database.Db.Workouts.CountAsync()).Should().Be(0);
    }

    private static async Task<(Movement Movement, Equipment Equipment)> AddDependenciesAsync(RepositoryTestDatabase database)
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Unilateral);
        movement.AddExecutionPosition("Bottom", MovementPositionType.End, true, true);
        var equipment = Equipment.NewBuiltIn("Rack", "Fixture");
        database.Db.AddRange(category, movement, equipment);
        await database.Db.SaveChangesAsync();
        return (movement, equipment);
    }

    private static ExerciseInteractiveImport CreateImporter(RepositoryTestDatabase database) =>
        new(new DbContextOptionsBuilder<PRLabPgDBContext>().UseSqlite(database.Db.Database.GetDbConnection()).Options, new DevSystemUserProvider(), new PRLabLogger());
    private static ExerciseImportJsonDto Seed(string name) => new() { Name = name, Action = ImportOperation.CreateOrUpdate, Steps = [Step()] };
    private static ExerciseStepsImportJsonDto Step() => new() { Sequence = 1, Movement = new() { Name = "Squat" }, Target = new() { Value = 5, TargetType = WorkTargetType.Repetitions } };
    private static string Serialize(params ExerciseImportJsonDto[] items) => ImportDocumentFixture.Serialize(items);
    private static string[] Ids(EntityImportPreview<ExerciseImportJsonDto> preview) => preview.Items.Select(item => item.ItemId).ToArray();
}
