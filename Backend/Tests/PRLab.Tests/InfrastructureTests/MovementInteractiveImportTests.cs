using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Movement;
using PRLab.ImportExport.Import;
using PRLab.ImportExport.FromJson;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MovementInteractiveImportTests
{
    [Fact]
    public async Task AllFieldsAndRelationshipsRoundTripWithoutPreviewPersistence()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var positionId = Guid.NewGuid();
        var seed = Seed("Squat") with
        {
            Aliases = ["Air squat"], Description = new() { Content = "Description" },
            AllowedLoadTargetTypes = [LoadTargetType.BodyWeight],
            EquipmentRequirements = [new() { GroupKey = "rack", Kind = EquipmentRequirementKind.RequiredGroup, Options = [new() { Name = "Rack" }] }],
            Muscles = [new() { Name = "Quadriceps", Role = MuscleRole.Primary }],
            Patterns = [MovementPattern.Squat], PrimaryPattern = MovementPattern.Squat,
            Technique = MovementTechnique.Strict, Laterality = MovementLaterality.Unilateral,
            ExecutionPositions = [new(positionId, "Bottom", MovementPositionType.End, true, true)],
            DefaultExecutionPositions = [new(RepPositionExecutionIntent.Pause, positionId)],
            VisibilityScope = VisibilityScope.Public
        };
        var json = Serialize(seed);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Create);
        preview.Items.Single().Resolved!.Entity.EquipmentRequirements.Single().Options.Single().Name.Should().Be("Rack");
        (await database.Db.Movements.CountAsync()).Should().Be(0);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Movements.ForFullRead().WithAliases().SingleAsync();
        var exported = MovementImportJsonDto.FromMovement(saved);
        exported.ExecutionPositions.Should().Equal(seed.ExecutionPositions);
        exported.DefaultExecutionPositions.Should().Equal(seed.DefaultExecutionPositions);
        exported.Technique.Should().Be(seed.Technique);
        exported.VisibilityScope.Should().Be(seed.VisibilityScope);
        exported.Aliases.Should().Equal(seed.Aliases!);
        exported.Muscles.Single().Name.Should().Be("Quadriceps");
        var audit = saved.Audit;
        var roundTrip = await importer.PreviewAsync(Serialize(exported with { Action = ImportOperation.CreateOrUpdate }), SeedExecutionOptions.Default);
        roundTrip.Items.Single().Errors.Should().BeEmpty();
        roundTrip.Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        (await importer.ExecuteAsync(Serialize(exported with { Action = ImportOperation.CreateOrUpdate }), SeedExecutionOptions.Default, Ids(roundTrip))).Committed.Should().BeTrue();
        (await database.Db.Movements.ForFullRead().SingleAsync()).Audit.Should().Be(audit);
    }

    [Fact]
    public async Task VariantsResolveForwardReferencesAndRejectDeselectedNewParents()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Child") with { VariantOf = new() { Name = "Parent" } }, Seed("Parent"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Create);
        preview.Items[0].Resolved!.Entity.VariantOf!.Id.Should().Be(preview.Items[1].Resolved!.Entity.Id);
        var rejected = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[0].ItemId]);
        rejected.Committed.Should().BeFalse();
        rejected.Errors.Should().Contain(error => error.Contains("selected"));
        (await database.Db.Movements.CountAsync()).Should().Be(0);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var child = await database.Db.Movements.ForFullRead().SingleAsync(entity => entity.Name == "Child");
        child.VariantOf!.Name.Should().Be("Parent");
        var exported = Serialize(MovementImportJsonDto.FromMovement(child) with { Action = ImportOperation.CreateOrUpdate });
        (await importer.PreviewAsync(exported, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
    }

    [Theory]
    [InlineData(ImportOperation.Ignore)]
    [InlineData(ImportOperation.CreateIfMissing)]
    public async Task IgnoredExistingEntriesDoNotChangeVariantParents(ImportOperation action)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var original = Serialize(Seed("Parent"), Seed("Other"), Seed("Child") with { VariantOf = new() { Name = "Parent" } });
        var initial = await importer.PreviewAsync(original, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(original, SeedExecutionOptions.Default, Ids(initial))).Committed.Should().BeTrue();
        var json = Serialize(Seed("Child") with { Action = action, VariantOf = new() { Name = "Missing parent is ignored" } });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Movements.ForFullRead().SingleAsync(entity => entity.Name == "Child")).VariantOf!.Name.Should().Be("Parent");
    }

    [Fact]
    public async Task CyclesMissingDependenciesAndInvalidSelectionsAreReportedWithoutWrites()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var cycle = await importer.PreviewAsync(Serialize(Seed("A") with { VariantOf = new() { Name = "B" } }, Seed("B") with { VariantOf = new() { Name = "A" } }), SeedExecutionOptions.Default);
        cycle.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Conflict);
        var json = Serialize(Seed("Bad category") with { Category = new() { Name = "Missing" } },
            Seed("Bad equipment") with { EquipmentRequirements = [new() { GroupKey = "x", Options = [new() { Name = "Missing" }] }] },
            Seed("Bad muscle") with { Muscles = [new() { Name = "Missing" }] }, Seed("Valid"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Take(3).Should().OnlyContain(item => item.Status == EntityImportStatus.Invalid);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[3].ItemId])).Committed.Should().BeTrue();
        (await database.Db.Movements.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ModesIdentityOwnershipAndReferenceIdPrecedenceFollowExistingSeeds()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var category = await database.Db.MovementCategories.SingleAsync();
        var owner = User.New("Owner");
        var existing = Movement.NewUserCreated("Existing", category, Description.New("Original"), owner,
            WorkTargetType.Repetitions, MovementLaterality.Bilateral, [WorkTargetType.Repetitions], VisibilityScope.Private);
        database.Db.AddRange(owner, existing);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var mismatched = Seed("Existing") with { Id = Guid.NewGuid() };
        (await importer.PreviewAsync(Serialize(mismatched), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Update);
        var full = await importer.PreviewAsync(Serialize(mismatched), SeedExecutionOptions.FullReseed);
        full.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.ExecuteAsync(Serialize(mismatched), SeedExecutionOptions.FullReseed, Ids(full))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Movements.ForFullRead().SingleAsync();
        saved.Id.Should().Be(existing.Id);
        saved.Ownership.Should().Be(existing.Ownership);
        saved.Visibility.Should().Be(existing.Visibility);
        var invalidId = Serialize(Seed("New") with { Category = new() { Id = Guid.NewGuid(), Name = "Strength" } });
        (await importer.PreviewAsync(invalidId, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Create);
        (await importer.PreviewAsync(invalidId, SeedExecutionOptions.FullReseed)).Items.Single().Status.Should().Be(EntityImportStatus.Create);
        var ignored = Serialize(Seed("Existing") with { Action = ImportOperation.Ignore });
        (await importer.PreviewAsync(ignored, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        (await importer.PreviewAsync(ignored, new() { ActionOverride = ImportOperation.CreateOrUpdate })).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
    }

    [Fact]
    public async Task ExecutionPositionsCannotReuseIdentifiersAcrossMovements()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var id = Guid.NewGuid();
        var positions = new[] { new MovementExecutionPositionImportJsonDto(id, "Bottom", MovementPositionType.End, true, false) };
        var json = Serialize(Seed("A") with { ExecutionPositions = positions }, Seed("B") with { ExecutionPositions = positions });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Conflict);
        var first = Serialize(Seed("A") with { ExecutionPositions = positions });
        (await importer.ExecuteAsync(first, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(first, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        var second = await importer.PreviewAsync(Serialize(Seed("B") with { ExecutionPositions = positions }), SeedExecutionOptions.Default);
        second.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
    }

    [Fact]
    public async Task SelectedVariantGraphIsRevalidatedWithoutChangingUnselectedMovements()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var initialJson = Serialize(Seed("A"), Seed("B") with { VariantOf = new() { Name = "A" } });
        var initial = await importer.PreviewAsync(initialJson, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(initialJson, SeedExecutionOptions.Default, Ids(initial))).Committed.Should().BeTrue();
        var json = Serialize(Seed("A") with { VariantOf = new() { Name = "B" } }, Seed("B"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Update);
        var rejected = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[0].ItemId]);
        rejected.Committed.Should().BeFalse();
        rejected.Errors.Should().Contain(error => error.Contains("cycle"));
        database.Db.ChangeTracker.Clear();
        (await database.Db.Movements.ForFullRead().SingleAsync(entity => entity.Name == "A")).VariantOfId.Should().BeNull();
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Movements.ForFullRead().SingleAsync(entity => entity.Name == "A")).VariantOf!.Name.Should().Be("B");
        (await database.Db.Movements.ForFullRead().SingleAsync(entity => entity.Name == "B")).VariantOfId.Should().BeNull();
    }

    [Fact]
    public async Task ExistingParentsNeedNotBeSelectedAndDeletedDependenciesAreRevalidated()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var parentJson = Serialize(Seed("Parent"));
        (await importer.ExecuteAsync(parentJson, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(parentJson, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var parentAudit = (await database.Db.Movements.ForFullRead().SingleAsync()).Audit;
        var childJson = Serialize(Seed("Child") with { VariantOf = new() { Name = "Parent" }, Muscles = [new() { Name = "Quadriceps" }] });
        var preview = await importer.PreviewAsync(childJson, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Create);
        var muscle = await database.Db.Muscles.SingleAsync();
        muscle.Delete();
        await database.Db.SaveChangesAsync();
        var result = await importer.ExecuteAsync(childJson, SeedExecutionOptions.Default, Ids(preview));
        result.Committed.Should().BeFalse();
        (await database.Db.Movements.CountAsync()).Should().Be(1);
        (await database.Db.Movements.ForFullRead().SingleAsync()).Audit.Should().Be(parentAudit);
        var validJson = Serialize(Seed("Child") with { VariantOf = new() { Name = "Parent" } });
        (await importer.ExecuteAsync(validJson, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(validJson, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Movements.ForFullRead().SingleAsync(entity => entity.Name == "Parent")).Audit.Should().Be(parentAudit);
    }

    [Fact]
    public async Task PreviewProtectsPositionsReferencedByExercises()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var category = await database.Db.MovementCategories.SingleAsync();
        var movement = Movement.NewBuiltIn("Referenced", category.Id, "Original", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var position = movement.AddExecutionPosition("Bottom", MovementPositionType.End, true, false);
        var exercise = Exercise.NewBuiltIn("Paused", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), executionDetails: RepExecutionDetails.New(positionExecutions:
            [RepPositionExecutionDetails.New(position.Id, RepPositionExecutionIntent.Pause, 2)]), movement: movement);
        database.Db.AddRange(movement, exercise);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Referenced"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
        preview.Items.Single().Errors.Should().Contain(error => error.Contains("referenced"));
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeFalse();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Movements.ForFullRead().SingleAsync()).ExecutionPositions.Should().ContainSingle();
    }

    [Theory]
    [InlineData("[{\"Name\":\"Invalid\",\"Category\":null}]")]
    [InlineData("[{\"Name\":\"Invalid\",\"Muscles\":[null]}]")]
    [InlineData("[{\"Name\":\"Invalid\",\"EquipmentRequirements\":[{\"Options\":null}]}]")]
    public async Task NullRelationshipsAreReportedAsInvalid(string json)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        (await CreateImporter(database).PreviewAsync(ImportDocumentFixture.WrapDataEntries<MovementImportJsonDto>(json), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Invalid);
    }

    [Fact]
    public async Task InvalidNewVariantParentsInvalidateDependentPreviewRows()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var json = Serialize(Seed("Grandchild") with { VariantOf = new() { Name = "Child" } },
            Seed("Child") with { VariantOf = new() { Name = "Parent" } },
            Seed("Parent") with { VariantOf = new() { Name = "Missing" } });
        var preview = await CreateImporter(database).PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Conflict);
        (await database.Db.Movements.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdatesReplaceRelationshipsAndPreserveUnchangedDescriptionsAndDependencyEntities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddDependenciesAsync(database);
        var importer = CreateImporter(database);
        var original = Seed("Existing") with
        {
            Description = new() { Content = "Unchanged description" }, Aliases = ["Old alias"],
            Muscles = [new() { Name = "Quadriceps", Role = MuscleRole.Primary }],
            EquipmentRequirements = [new() { GroupKey = "rack", Kind = EquipmentRequirementKind.RequiredGroup, Options = [new() { Name = "Rack" }] }],
            Patterns = [MovementPattern.Squat]
        };
        var initialJson = Serialize(original);
        (await importer.ExecuteAsync(initialJson, SeedExecutionOptions.Default, Ids(await importer.PreviewAsync(initialJson, SeedExecutionOptions.Default)))).Committed.Should().BeTrue();
        database.Db.Add(MovementCategory.NewBuiltIn("Other category", "Other", BaseMovementCategory.Cardio));
        await database.Db.SaveChangesAsync();
        var equipmentAudit = (await database.Db.Equipments.SingleAsync()).Audit;
        var muscleAudit = (await database.Db.Muscles.SingleAsync()).Audit;
        var json = Serialize(original with
        {
            Category = new() { Name = "Other category" }, Aliases = ["New alias"],
            Muscles = [], EquipmentRequirements = [], Patterns = [MovementPattern.Hinge],
            Technique = MovementTechnique.Strict, Laterality = MovementLaterality.Unilateral,
            AllowedLoadTargetTypes = [LoadTargetType.BodyWeight]
        });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        var row = preview.Items.Single();
        row.Status.Should().Be(EntityImportStatus.Update);
        row.ChangedFields.Should().Contain(["Category", "Aliases", "Muscles", "EquipmentRequirements", "Patterns", "Technique", "Laterality", "AllowedLoadTargetTypes"]);
        row.ChangedFields.Should().NotContain("Description");
        row.Resolved!.Entity.Category.Name.Should().Be("Other category");
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Movements.ForFullRead().WithAliases().SingleAsync();
        saved.MovementCategory.Name.Should().Be("Other category");
        saved.Muscles.Should().BeEmpty();
        saved.EquipmentRequirements.Should().BeEmpty();
        saved.Aliases.Select(alias => alias.Alias.Value).Should().BeEquivalentTo(["Old alias", "New alias"]);
        saved.Description.GetContent().Should().Be("Unchanged description");
        (await database.Db.Equipments.SingleAsync()).Audit.Should().Be(equipmentAudit);
        (await database.Db.Muscles.SingleAsync()).Audit.Should().Be(muscleAudit);
    }

    private static async Task AddDependenciesAsync(RepositoryTestDatabase database)
    {
        database.Db.AddRange(MovementCategory.NewBuiltIn("Strength", "Category", BaseMovementCategory.Resistance),
            Equipment.NewBuiltIn("Rack", Description.None()), Muscle.New("Quadriceps", null, BodySection.LowerBody, Description.None()));
        await database.Db.SaveChangesAsync();
    }

    private static MovementInteractiveImport CreateImporter(RepositoryTestDatabase database) =>
        new(new DbContextOptionsBuilder<PRLabPgDBContext>().UseSqlite(database.Db.Database.GetDbConnection()).Options, new DevSystemUserProvider(), new PRLabLogger());

    private static MovementImportJsonDto Seed(string name) => new()
    {
        Name = name, Category = new() { Name = "Strength" }, Action = ImportOperation.CreateOrUpdate,
        DefaultWorkTargetType = WorkTargetType.Repetitions, AllowedWorkTargetTypes = [WorkTargetType.Repetitions]
    };

    private static string Serialize(params MovementImportJsonDto[] items) => ImportDocumentFixture.Serialize(items);
    private static string[] Ids(EntityImportPreview<MovementImportJsonDto> preview) => preview.Items.Select(item => item.ItemId).ToArray();
}
