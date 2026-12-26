using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed partial class WorkoutInteractiveImportTests
{
    [Fact]
    public async Task PreviewDoesNotPersistAndRoundTripIsUnchangedIncludingAuditAndDependencies()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var exercise = await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var seed = Seed("Round trip");
        var preview = await importer.PreviewAsync(Serialize(seed), SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        preview.Items.Single().Status.Should().Be(SeedImportStatus.Create);
        (await database.Db.Workouts.CountAsync()).Should().Be(0);
        var result = await importer.ExecuteAsync(Serialize(seed), SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var saved = await ReadAsync(database, "Round trip");
        saved.Blocks.Single().Id.Value.Should().Be(seed.Blocks.Single().Id!.Value);
        saved.Blocks.Single().WorkoutBlock.Segments.Single().Steps.Single().Id.Value
            .Should().Be(seed.Blocks.Single().Block.Segments.Single().Steps.Single().Id!.Value);
        var audit = saved.Audit;
        var exported = WorkoutSeedJsonDto.FromWorkout(saved) with { Action = SeedAction.CreateOrUpdate };
        var same = await importer.PreviewAsync(Serialize(exported), SeedExecutionOptions.Default);
        same.Items.Single().Status.Should().Be(SeedImportStatus.Unchanged);
        same.Items.Single().ChangedFields.Should().BeEmpty();
        (await importer.ExecuteAsync(Serialize(exported), SeedExecutionOptions.Default, Ids(same))).Committed.Should().BeTrue();
        (await ReadAsync(database, "Round trip")).Audit.Should().Be(audit);
        (await database.Db.Exercises.AsNoTracking().SingleAsync()).Audit.Should().Be(exercise.Audit);
        (await database.Db.SeedHistory.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(SeedAction.Ignore)]
    [InlineData(SeedAction.CreateIfMissing)]
    [InlineData(SeedAction.CreateOrUpdate)]
    public async Task EffectiveActionsGateTheWholeAggregate(SeedAction action)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Actions"));
        var saved = await ReadAsync(database, "Actions");
        var dto = WorkoutSeedJsonDto.FromWorkout(saved) with { Action = action, Description = new() { Content = "Changed" } };
        var json = Serialize(dto);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(action == SeedAction.CreateOrUpdate ? SeedImportStatus.Update : SeedImportStatus.Ignored);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        (await ReadAsync(database, "Actions")).Description.GetContent().Should().Be(action == SeedAction.CreateOrUpdate ? "Changed" : null);
        var forced = new SeedExecutionOptions { ActionOverride = SeedAction.CreateOrUpdate };
        var forcePreview = await importer.PreviewAsync(json, forced);
        (await importer.ExecuteAsync(json, forced, Ids(forcePreview))).Committed.Should().BeTrue();
        (await ReadAsync(database, "Actions")).Description.GetContent().Should().Be("Changed");
    }

    [Fact]
    public async Task FullReseedIgnoresSuppliedIdsAndUsesReferenceNames()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var seed = Seed("Reseed");
        var block = seed.Blocks.Single().Block;
        var segment = block.Segments.Single();
        seed = seed with { Blocks = [seed.Blocks.Single() with { Block = block with { Segments = [segment with
        {
            Steps = [segment.Steps.Single() with { Exercise = new() { Id = Guid.NewGuid(), Name = "Squat" } }]
        }] } }] };
        (await importer.PreviewAsync(Serialize(seed), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(SeedImportStatus.Invalid);
        var preview = await importer.PreviewAsync(Serialize(seed), SeedExecutionOptions.FullReseed);
        preview.Items.Single().Status.Should().Be(SeedImportStatus.Create);
        (await importer.ExecuteAsync(Serialize(seed), SeedExecutionOptions.FullReseed, Ids(preview))).Committed.Should().BeTrue();
        var saved = await ReadAsync(database, "Reseed");
        saved.Id.Value.Should().NotBe(seed.Id!.Value);
        saved.Blocks.Single().Id.Value.Should().NotBe(seed.Blocks.Single().Id!.Value);
        saved.Blocks.Single().WorkoutBlock.Id.Value.Should().NotBe(block.Id!.Value);
        saved.Blocks.Single().WorkoutBlock.Segments.Single().Id.Value.Should().NotBe(segment.Id!.Value);
        var same = await importer.PreviewAsync(Serialize(seed), SeedExecutionOptions.FullReseed);
        same.Items.Single().Resolved!.Entity.Blocks.Should().BeEquivalentTo(same.Items.Single().Existing!.Entity.Blocks);
        same.Items.Single().Status.Should().Be(SeedImportStatus.Unchanged);
    }

    [Fact]
    public async Task NestedChangesOrderingAndSelectiveExecutionPreserveIdentities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var first = Seed("Selected");
        var segment = first.Blocks.Single().Block.Segments.Single();
        first = first with { Blocks = [first.Blocks.Single() with { Block = first.Blocks.Single().Block with
        {
            Segments = [segment with { Steps = [segment.Steps.Single(), segment.Steps.Single() with { Id = Guid.NewGuid(), Sequence = 2, Notes = "Second" }] }]
        } }] };
        await ImportAsync(importer, first, Seed("Unselected"));
        var saved = await ReadAsync(database, "Selected");
        var exported = WorkoutSeedJsonDto.FromWorkout(saved) with { Action = SeedAction.CreateOrUpdate };
        var originalSteps = exported.Blocks.Single().Block.Segments.Single().Steps;
        var changed = exported with { Blocks = [exported.Blocks.Single() with { Block = exported.Blocks.Single().Block with
        {
            Segments = [exported.Blocks.Single().Block.Segments.Single() with { Steps =
            [originalSteps[1] with { Sequence = 1, Prescription = originalSteps[1].Prescription! with { Notes = "Nested change" } }, originalSteps[0] with { Sequence = 2 }] }]
        } }] };
        var unselected = WorkoutSeedJsonDto.FromWorkout(await ReadAsync(database, "Unselected")) with
        { Action = SeedAction.CreateOrUpdate, Description = new() { Content = "Unselected change" } };
        var json = Serialize(changed, unselected);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items[0].Status.Should().Be(SeedImportStatus.Update);
        preview.Items[0].ChangedFields.Should().Contain("Blocks");
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[0].ItemId]);
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        result.Items[1].Status.Should().Be(SeedImportStatus.NotSelected);
        var updated = await ReadAsync(database, "Selected");
        updated.Blocks.Single().Id.Should().Be(saved.Blocks.Single().Id);
        updated.Blocks.Single().WorkoutBlock.Segments.Single().Steps.Select(step => step.Id.Value)
            .Should().Equal(originalSteps.Reverse().Select(step => step.Id!.Value));
        (await ReadAsync(database, "Unselected")).Description.GetContent().Should().BeNull();
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items[0].Status.Should().Be(SeedImportStatus.Unchanged);
    }

    [Fact]
    public async Task SharedBlockChangesCloneWithoutChangingOtherWorkout()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Shared first"));
        var first = await database.Db.Workouts.ForFullWrite().SingleAsync();
        var other = Workout.NewBuiltIn("Shared second", (string?)null);
        other.AddBlock(WorkoutBlockAssignment.New(other.Id, first.Blocks.Single().WorkoutBlock, 1));
        database.Db.Workouts.Add(other);
        await database.Db.SaveChangesAsync();
        var originalBlockId = first.Blocks.Single().WorkoutBlockId;
        var dto = WorkoutSeedJsonDto.FromWorkout(first) with { Action = SeedAction.CreateOrUpdate };
        dto = dto with { Blocks = [dto.Blocks.Single() with { Block = dto.Blocks.Single().Block with { Name = "Edited clone" } }] };
        var preview = await importer.PreviewAsync(Serialize(dto), SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        (await database.Db.WorkoutBlocks.CountAsync()).Should().Be(1);
        var result = await importer.ExecuteAsync(Serialize(dto), SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        (await ReadAsync(database, "Shared first")).Blocks.Single().WorkoutBlockId.Should().NotBe(originalBlockId);
        var unchanged = await ReadAsync(database, "Shared second");
        unchanged.Blocks.Single().WorkoutBlockId.Should().Be(originalBlockId);
        unchanged.Blocks.Single().WorkoutBlock.Name.Should().Be("Main");
    }

    [Fact]
    public async Task PreviewRejectsMissingDependenciesInvalidPrescriptionsAndIdentityConflicts()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var missing = Seed("Missing");
        var block = missing.Blocks.Single().Block;
        missing = missing with { Blocks = [missing.Blocks.Single() with { Block = block with { Segments = [block.Segments.Single() with
        { Steps = [block.Segments.Single().Steps.Single() with { Exercise = new() { Name = "Missing" } }] }] } }] };
        var invalid = Seed("Invalid");
        invalid = invalid with { Blocks = [invalid.Blocks.Single() with { Block = invalid.Blocks.Single().Block with { BlockRepeatPrescription = new() { RepeatCount = 0 } } }] };
        var json = Serialize(missing, invalid, Seed("Valid"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Take(2).Should().OnlyContain(entry => entry.Status == SeedImportStatus.Invalid);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[2].ItemId])).Committed.Should().BeTrue();
        var owner = Seed("Owner");
        await ImportAsync(importer, owner);
        var conflict = owner with { Id = Guid.NewGuid(), Name = "Other" };
        (await importer.PreviewAsync(Serialize(conflict), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(SeedImportStatus.Conflict);
    }

    [Fact]
    public async Task ExecutionRevalidatesDependencyRemovedSincePreview()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var exercise = await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Later"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        ((PRLab.Domain.Model.Interface.IAudited)exercise).MarkDeleted();
        await database.Db.SaveChangesAsync();
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        (await database.Db.Workouts.CountAsync()).Should().Be(0);
    }

    private static async Task<Exercise> AddExerciseAsync(RepositoryTestDatabase database)
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var exercise = Exercise.NewBuiltIn("Squat", (string?)null);
        exercise.AddStep(movement.Id, WorkTarget.ForReps(5));
        database.Db.AddRange(category, movement, exercise);
        await database.Db.SaveChangesAsync();
        return exercise;
    }

    private static async Task<Workout> ReadAsync(RepositoryTestDatabase database, string name)
    {
        database.Db.ChangeTracker.Clear();
        return await database.Db.Workouts.ForFullRead().SingleAsync(workout => workout.Name == name);
    }

    private static async Task ImportAsync(WorkoutInteractiveImport importer, params WorkoutSeedJsonDto[] seeds)
    {
        var json = Serialize(seeds);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == SeedImportStatus.Create);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
    }

    private static WorkoutInteractiveImport CreateImporter(RepositoryTestDatabase database) => new(
        new DbContextOptionsBuilder<PRLabPgDBContext>().UseSqlite(database.Db.Database.GetDbConnection()).Options,
        new DevSystemUserProvider(), new PRLabLogger());

    private static WorkoutSeedJsonDto Seed(string name) => new()
    {
        Id = Guid.NewGuid(), Name = name, Action = SeedAction.CreateOrUpdate,
        Blocks = [new() { Id = Guid.NewGuid(), Sequence = 1, Block = new()
        {
            Id = Guid.NewGuid(), Name = "Main", BlockType = WorkoutBlockType.Strength, BlockRepeatPrescription = new() { RepeatCount = 1 },
            Segments = [new() { Id = Guid.NewGuid(), Name = "Work", Sequence = 1, WorkMode = WorkMode.ForTime,
                Steps = [new() { Id = Guid.NewGuid(), Sequence = 1, StepKind = WorkoutStepKind.Exercise,
                    Exercise = new() { Name = "Squat" }, Prescription = new() { WorkTarget = new() { Value = 5, TargetType = WorkTargetType.Repetitions } } }] }]
        } }]
    };
    private static string Serialize(params WorkoutSeedJsonDto[] seeds) => JsonSerializer.Serialize(seeds,
        new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } });
    private static string[] Ids(SeedImportPreview<WorkoutSeedJsonDto> preview) => preview.Items.Select(item => item.ItemId).ToArray();
}
