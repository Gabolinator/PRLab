using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.Import;
using PRLab.ImportExport.FromJson;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MovementCategoryInteractiveImportTests
{
    [Fact]
    public async Task PreviewAndSelectiveExecutionPreserveOwnershipHistoryAndUnselectedCategories()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Owner");
        var existing = MovementCategory.NewUserCreated("Resistance", BaseMovementCategory.Resistance, Description.New("Original"), owner);
        var unchanged = MovementCategory.NewBuiltIn("Cardio", "Same description", BaseMovementCategory.Cardio);
        var unselected = MovementCategory.NewBuiltIn("Mobility", "Keep me", BaseMovementCategory.Mobility);
        database.Db.AddRange(owner, existing, unchanged, unselected, SeedHistory.New("DevelopmentMovementCategorySeed", "1.0.0", DateTimeOffset.UtcNow));
        await database.Db.SaveChangesAsync();
        var unchangedAudit = unchanged.Audit;
        var json = Serialize(Seed("Resistance", BaseMovementCategory.Hybrid, "Updated"),
            Seed("Cardio", BaseMovementCategory.Cardio, "Same description"),
            Seed("Bodyweight", BaseMovementCategory.BodyWeight),
            Seed("Mobility", BaseMovementCategory.Resistance, "Do not modify"));
        var importer = CreateImporter(database);

        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Errors.Should().BeEmpty();
        preview.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Update, EntityImportStatus.Unchanged, EntityImportStatus.Create, EntityImportStatus.Update);
        preview.Items[0].ChangedFields.Should().BeEquivalentTo([nameof(MovementCategory.Description), nameof(MovementCategory.BaseMovementCategory)]);
        preview.Items[0].Resolved!.Entity.Origin.Should().Be(DataOrigin.UserCreated);
        preview.Items[0].Resolved!.Entity.OwnerUserId.Should().Be(owner.Id.Value);
        preview.Items[1].ChangedFields.Should().BeEmpty();
        database.Db.ChangeTracker.HasChanges().Should().BeFalse();
        existing.Description.GetContent().Should().Be("Original");
        (await database.Db.MovementCategories.CountAsync()).Should().Be(3);

        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, preview.Items.Take(3).Select(item => item.ItemId).ToArray());
        result.Committed.Should().BeTrue();
        result.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Update, EntityImportStatus.Unchanged, EntityImportStatus.Create, EntityImportStatus.NotSelected);
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.MovementCategories.ForFullRead().ToListAsync();
        var updated = saved.Single(item => item.Id == existing.Id);
        updated.BaseMovementCategory.Should().Be(BaseMovementCategory.Hybrid);
        updated.Description.GetContent().Should().Be("Updated");
        updated.Ownership.Should().Be(existing.Ownership);
        updated.Visibility.Should().Be(existing.Visibility);
        saved.Single(item => item.Id == unchanged.Id).Audit.Should().Be(unchangedAudit);
        saved.Single(item => item.Id == unselected.Id).Description.GetContent().Should().Be("Keep me");
        saved.Should().HaveCount(4);
        (await database.Db.SeedHistory.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ModesRespectActionsOverrideIgnoreAndIgnoreIdsOnlyForFullReseed()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var existing = MovementCategory.NewBuiltIn("Existing", "Original", BaseMovementCategory.Resistance);
        database.Db.Add(existing);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = ImportDocumentFixture.WrapDataEntries<MovementCategoryImportJsonDto>("""[{"Name":"Existing","BaseMovementCategory":"Cardio","Action":"CreateIfMissing"},{"Name":"New","Action":"Ignore"}]""");
        var respect = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        respect.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Ignored, EntityImportStatus.Ignored);
        var force = await importer.PreviewAsync(json, new SeedExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate });
        force.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Update, EntityImportStatus.Create);
        var suppliedId = Guid.NewGuid();
        var idJson = Serialize(new MovementCategoryImportJsonDto { Id = suppliedId, Name = "Existing", Action = ImportOperation.Ignore, BaseMovementCategory = BaseMovementCategory.Cardio });
        (await importer.PreviewAsync(idJson, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        var full = await importer.PreviewAsync(idJson, SeedExecutionOptions.FullReseed);
        full.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        var execution = await importer.ExecuteAsync(idJson, SeedExecutionOptions.FullReseed, [full.Items.Single().ItemId]);
        execution.Committed.Should().BeTrue();
        execution.Items.Single().Resolved!.Entity.Id.Should().Be(existing.Id.Value);
        (await database.Db.SeedHistory.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task InvalidEntriesAndConflictsRejectTheSelectedBatchAndRevalidateAgainstDatabase()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(database);
        (await importer.PreviewAsync("{", SeedExecutionOptions.Default)).Errors.Should().NotBeEmpty();
        var json = Serialize(Seed("Valid"), Seed(""), Seed("Duplicate"), Seed("duplicate"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Create, EntityImportStatus.Invalid, EntityImportStatus.Conflict, EntityImportStatus.Conflict);
        var rejected = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, preview.Items.Select(item => item.ItemId).ToArray());
        rejected.Committed.Should().BeFalse();
        (await database.Db.MovementCategories.CountAsync()).Should().Be(0);

        var id = Guid.NewGuid();
        var staleJson = Serialize(new MovementCategoryImportJsonDto { Id = id, Name = "New", Action = ImportOperation.CreateOrUpdate });
        var stale = await importer.PreviewAsync(staleJson, SeedExecutionOptions.Default);
        database.Db.Add(MovementCategory.NewBuiltIn("New", "Conflicting record", BaseMovementCategory.Cardio));
        await database.Db.SaveChangesAsync();
        var conflict = await importer.ExecuteAsync(staleJson, SeedExecutionOptions.Default, [stale.Items.Single().ItemId]);
        conflict.Committed.Should().BeFalse();
        conflict.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
    }

    [Fact]
    public async Task BuiltInExportsRoundTripAndConfiguredSeederRetainsLegacyUpdateBehavior()
    {
        await using var source = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Strength", "Resistance training", BaseMovementCategory.Resistance);
        source.Db.Add(category);
        await source.Db.SaveChangesAsync();
        var json = await new MovementCategoryJsonDataExporter(source.Db).ExportJsonAsync();
        await using var destination = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(destination);
        var options = new SeedExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate };
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        var preview = await importer.PreviewAsync(json, options);
        var first = await importer.ExecuteAsync(json, options, [preview.Items.Single().ItemId]);
        first.Committed.Should().BeTrue();
        var transferred = JsonMovementCategoryImportFactory.Deserialize(await new MovementCategoryJsonDataExporter(destination.Db).ExportJsonAsync()).Single();
        transferred.Id.Should().NotBe(category.Id.Value);
        transferred.Name.Should().Be(category.Name);
        var repeat = await importer.PreviewAsync(json, options);
        repeat.Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        (await importer.ExecuteAsync(json, options, [repeat.Items.Single().ItemId])).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);

        var user = new DevSystemUserProvider();
        var seeder = new MovementCategorySeeder(destination.Db, user, new JsonMovementCategoryImportFactory(user, new ContentSource(json)), new PRLabLogger());
        (await seeder.SeedAsync(options)).ChangeCount.Should().Be(1);
        (await destination.Db.SeedHistory.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task OwnedSourceMetadataIsExportedAndUpdatesPreserveDestinationOwnership()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Owner");
        var owned = MovementCategory.NewUserCreated("Owned", BaseMovementCategory.Hybrid, Description.None(), owner);
        database.Db.AddRange(owner, owned);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var exported = await new MovementCategoryJsonDataExporter(database.Db).ExportJsonAsync();
        var dto = JsonMovementCategoryImportFactory.Deserialize(exported).Single();
        dto.Origin.Should().Be(DataOrigin.UserCreated);
        dto.OwnerUserId.Should().Be(owner.Id.Value);
        var sourceMetadata = EntityImportJson.Read<MovementCategoryImportJsonDto>(exported).Items.Single().Source!;
        sourceMetadata.Origin.Should().Be(DataOrigin.UserCreated);
        sourceMetadata.OwnerUserId.Should().Be(owner.Id.Value);
        (await importer.PreviewAsync(exported, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        var explicitOwner = Serialize(new MovementCategoryImportJsonDto { Id = owned.Id.Value, Name = "Owned", Origin = DataOrigin.UserCreated, OwnerUserId = owner.Id.Value, Action = ImportOperation.CreateOrUpdate });
        (await importer.PreviewAsync(explicitOwner, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.PreviewAsync(explicitOwner, SeedExecutionOptions.FullReseed)).Items.Single().Status.Should().Be(EntityImportStatus.Update);
    }

    [Fact]
    public async Task SharedDescriptionCannotBeChangedThroughMovementCategoryImport()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var description = Description.New("Shared description");
        var category = MovementCategory.NewBuiltIn("Strength", BaseMovementCategory.Resistance, description);
        var equipment = Equipment.NewBuiltIn("Barbell", description);
        database.Db.AddRange(category, equipment);
        await database.Db.SaveChangesAsync();

        var importer = CreateImporter(database);
        var json = Serialize(Seed("Strength", description: "Changed description"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items.Single().ItemId]);
        result.Committed.Should().BeFalse();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Equipments.ForFullRead().SingleAsync()).Description.GetContent().Should().Be("Shared description");
        (await database.Db.MovementCategories.ForFullRead().SingleAsync()).Description.GetContent().Should().Be("Shared description");
    }

    private static MovementCategoryInteractiveImport CreateImporter(RepositoryTestDatabase database) =>
        new(new DbContextOptionsBuilder<PRLabPgDBContext>().UseSqlite(database.Db.Database.GetDbConnection()).Options, new DevSystemUserProvider(), new PRLabLogger());

    private static MovementCategoryImportJsonDto Seed(string name, BaseMovementCategory category = BaseMovementCategory.Resistance, string? description = null) =>
        new() { Name = name, BaseMovementCategory = category, Action = ImportOperation.CreateOrUpdate, Description = new() { Content = description } };

    private static string Serialize(params MovementCategoryImportJsonDto[] items) => ImportDocumentFixture.Serialize(items);
    private sealed record ContentSource(string Json) : ISeedJsonSource { public string ReadJson(EntityType entity) => Json; }
}
