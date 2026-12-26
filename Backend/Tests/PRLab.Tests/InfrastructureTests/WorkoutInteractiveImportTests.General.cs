using PRLab.Application.Models.Import;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.Tests.InfrastructureTests;

public sealed partial class WorkoutInteractiveImportTests
{
    [Fact]
    public async Task ImportedWorkoutsSupportIndependentDestinationOwnershipAndDuplicateNames()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var actor = User.New("Import administrator", UserRole.Admin);
        var owner = User.New("Destination owner", UserRole.User);
        database.Db.Users.AddRange(actor, owner);
        await database.Db.SaveChangesAsync();

        var importer = CreateImporter(database);
        var source = Seed("Repeatable workout");
        var document = new EntityImportDocument<WorkoutImportJsonDto>(EntityImportJson.Format, EntityImportJson.Version,
            EntityType.Workout, [new(source, new EntityImportSource(source.Id, DataOrigin.BuiltIn, null, VisibilityScope.Public),
                ImportOperation.Create, new EntityCreationPreferences(OwnerUserId: owner.Id.Value))]);
        var options = new SeedExecutionOptions { Actor = actor };

        var preview = await importer.PreviewAsync(document, options);
        preview.Items.Single().Errors.Should().BeEmpty();
        var resolved = preview.Items.Single().Resolved!.Entity;
        resolved.Origin.Should().Be(DataOrigin.Imported);
        resolved.OwnerUserId.Should().Be(owner.Id.Value);
        resolved.VisibilityScope.Should().Be(VisibilityScope.Private);
        resolved.Provenance!.SourceType.Should().Be(ImportSourceType.JsonFile);
        resolved.Blocks.Single().Block.Origin.Should().Be(DataOrigin.Imported);
        resolved.Blocks.Single().Block.OwnerUserId.Should().Be(owner.Id.Value);
        (await database.Db.Workouts.CountAsync()).Should().Be(0);

        var first = await importer.ExecuteAsync(document, options, Ids(preview));
        first.Committed.Should().BeTrue();
        var secondPreview = await importer.PreviewAsync(document, options);
        secondPreview.Items.Single().Status.Should().Be(EntityImportStatus.Create);
        (await importer.ExecuteAsync(document, options, Ids(secondPreview))).Committed.Should().BeTrue();

        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Workouts.ForFullRead().ToListAsync();
        saved.Should().HaveCount(2).And.OnlyContain(workout => workout.Name == source.Name &&
            workout.Ownership.OwnerUserId == owner.Id && workout.Audit.CreatedBy == actor.Id);
        saved.Select(workout => workout.Provenance!.ContentFingerprint).Distinct().Should().ContainSingle();
    }

    [Fact]
    public async Task ExplicitUpdatePreservesDestinationOwnershipAndRejectsStalePreview()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var actor = User.New("Import administrator", UserRole.Admin);
        var owner = User.New("Destination owner", UserRole.User);
        database.Db.Users.AddRange(actor, owner);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var source = Seed("Target workout");
        var create = new EntityImportDocument<WorkoutImportJsonDto>(EntityImportJson.Format, EntityImportJson.Version,
            EntityType.Workout, [new(source, Operation: ImportOperation.Create, Creation: new EntityCreationPreferences(OwnerUserId: owner.Id.Value))]);
        var options = new SeedExecutionOptions { Actor = actor };
        var created = await importer.ExecuteAsync(create, options, Ids(await importer.PreviewAsync(create, options)));
        created.Committed.Should().BeTrue();
        var target = await ReadAsync(database, source.Name);
        var exported = WorkoutImportJsonDto.FromWorkout(target);
        var update = create with { Items = [new(exported with { Name = "Corrected workout" }, Operation: ImportOperation.Update,
            Creation: new EntityCreationPreferences(DataOrigin.BuiltIn), UpdateTargetId: target.Id.Value, UpdateVisibility: VisibilityScope.Public)] };

        var preview = await importer.PreviewAsync(update, options);
        preview.Items.Single().Errors.Should().BeEmpty();
        preview.Items.Single().Resolved!.Entity.Origin.Should().Be(DataOrigin.Imported);
        preview.Items.Single().Resolved!.Entity.OwnerUserId.Should().Be(owner.Id.Value);
        preview.Items.Single().Resolved!.Entity.VisibilityScope.Should().Be(VisibilityScope.Public);

        var modified = update with { Items = [update.Items.Single() with { Data = exported with { Name = "Different correction" } }] };
        (await importer.ExecuteAsync(modified, options, Ids(preview))).Committed.Should().BeFalse();
        (await importer.ExecuteAsync(update, options, Ids(preview))).Committed.Should().BeTrue();
        var saved = await ReadAsync(database, "Corrected workout");
        saved.Id.Should().Be(target.Id);
        saved.Ownership.Should().Be(target.Ownership);
        saved.Provenance.Should().Be(target.Provenance);
        saved.Visibility.Scope.Should().Be(VisibilityScope.Public);
    }

    [Fact]
    public async Task ConfirmationDetectsWhenAnEditedBlockBecomesSharedAfterPreview()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Primary"));
        var original = await ReadAsync(database, "Primary");
        var data = WorkoutImportJsonDto.FromWorkout(original) with { Action = ImportOperation.CreateOrUpdate };
        data = data with { Blocks = [data.Blocks.Single() with { Block = data.Blocks.Single().Block with { Name = "Edited" } }] };
        var json = Serialize(data);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Update);

        var tracked = await database.Db.Workouts.ForFullWrite().SingleAsync();
        var shared = Workout.NewBuiltIn("Sharing workout", (string?)null);
        shared.AddBlock(PRLab.Domain.Model.Join.WorkoutBlockAssignment.New(shared.Id, tracked.Blocks.Single().WorkoutBlock, 1));
        database.Db.Workouts.Add(shared);
        await database.Db.SaveChangesAsync();

        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        var fresh = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        fresh.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(fresh))).Committed.Should().BeTrue();
        var updated = await ReadAsync(database, "Primary");
        var unchanged = await ReadAsync(database, "Sharing workout");
        updated.Blocks.Single().WorkoutBlockId.Should().NotBe(unchanged.Blocks.Single().WorkoutBlockId);
        unchanged.Blocks.Single().WorkoutBlock.Name.Should().Be("Main");
        var current = WorkoutImportJsonDto.FromWorkout(updated) with { Action = ImportOperation.CreateOrUpdate };
        (await importer.PreviewAsync(Serialize(current), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
    }
}
