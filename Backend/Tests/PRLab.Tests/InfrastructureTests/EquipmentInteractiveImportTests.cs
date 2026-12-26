using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.Import;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.Modularity;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class EquipmentInteractiveImportTests
{
    [Fact]
    public async Task PreviewDeterminesOperationsWithoutModifyingTrackedEntitiesOrDatabase()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var existing = Equipment.NewBuiltIn("Dumbbell", "Old description");
        existing.AddAlias("DB");
        var unchanged = Equipment.NewBuiltIn("Bench", "Bench description");
        database.Db.AddRange(existing, unchanged);
        await database.Db.SaveChangesAsync();

        var json = Serialize(
            Seed("Dumbbell", ImportOperation.CreateOrUpdate) with
            {
                Id = existing.Id.Value,
                Description = new() { Content = "New description" },
                Aliases = ["Hand weight"]
            },
            EquipmentImportJsonDto.FromEquipment(unchanged) with { Action = ImportOperation.CreateOrUpdate },
            Seed("Barbell", ImportOperation.CreateIfMissing),
            Seed("Ignored", ImportOperation.Ignore),
            Seed("Other ignored", ImportOperation.Ignore));
        var importer = CreateImporter(database);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);

        preview.Errors.Should().BeEmpty();
        preview.Items.Select(item => item.Status).Should().Equal(
            EntityImportStatus.Update, EntityImportStatus.Unchanged, EntityImportStatus.Create,
            EntityImportStatus.Ignored, EntityImportStatus.Ignored);
        var update = preview.Items[0];
        update.Existing!.Equipment.Description!.Content.Should().Be("Old description");
        update.Resolved!.Equipment.Description!.Content.Should().Be("New description");
        update.Resolved.Equipment.Aliases.Should().BeEquivalentTo(["DB", "Hand weight"]);
        update.ChangedFields.Should().BeEquivalentTo([nameof(Equipment.Description), nameof(Equipment.Aliases)]);
        update.EffectiveAction.Should().Be(ImportOperation.CreateOrUpdate);
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items.Select(item => item.ItemId)
            .Should().Equal(preview.Items.Select(item => item.ItemId));

        existing.Description.GetContent().Should().Be("Old description");
        existing.Aliases.Select(alias => alias.Alias.Value).Should().Equal("DB");
        database.Db.ChangeTracker.HasChanges().Should().BeFalse();
        (await database.Db.Equipments.CountAsync()).Should().Be(2);
        (await database.Db.SeedHistory.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task SelectiveExecutionPreservesUnselectedEquipmentAndExistingHistory()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var existing = Equipment.NewBuiltIn("Dumbbell", "Old description");
        existing.AddAlias("DB");
        var unselected = Equipment.NewBuiltIn("Bench", "Original bench");
        var history = SeedHistory.New("DevelopmentEquipmentSeed", "1.2.0", DateTimeOffset.UtcNow);
        database.Db.AddRange(existing, unselected, history);
        await database.Db.SaveChangesAsync();

        var json = Serialize(
            Seed("Dumbbell", ImportOperation.CreateOrUpdate) with { Id = existing.Id.Value, Description = new() { Content = "Updated" }, Aliases = ["Hand weight"] },
            Seed("Barbell", ImportOperation.CreateIfMissing),
            Seed("Bench", ImportOperation.CreateOrUpdate) with { Description = new() { Content = "Should not change" } },
            Seed("Unselected new", ImportOperation.CreateOrUpdate),
            Seed("Skipped", ImportOperation.Ignore),
            Seed("", ImportOperation.CreateOrUpdate));
        var importer = CreateImporter(database);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        unselected.Rename("Pending local edit");
        var selected = new[] { preview.Items[0].ItemId, preview.Items[1].ItemId, preview.Items[4].ItemId };
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, selected);

        result.Committed.Should().BeTrue();
        result.Errors.Should().BeEmpty();
        result.Items.Select(item => item.Status).Should().Equal(
            EntityImportStatus.Update, EntityImportStatus.Create, EntityImportStatus.NotSelected,
            EntityImportStatus.NotSelected, EntityImportStatus.Ignored, EntityImportStatus.NotSelected);
        database.Db.ChangeTracker.HasChanges().Should().BeTrue();
        unselected.Name.Should().Be("Pending local edit");
        database.Db.ChangeTracker.Clear();
        var persisted = await database.Db.Equipments.ForFullRead().WithAliases().OrderBy(entity => entity.Name).ToListAsync();
        persisted.Select(entity => entity.Name).Should().Equal("Barbell", "Bench", "Dumbbell");
        persisted.Single(entity => entity.Name == "Bench").Description.GetContent().Should().Be("Original bench");
        var updated = persisted.Single(entity => entity.Name == "Dumbbell");
        updated.Description.GetContent().Should().Be("Updated");
        updated.Aliases.Select(relation => relation.Alias.Value).Should().BeEquivalentTo(["DB", "Hand weight"]);
        (await database.Db.SeedHistory.ToListAsync()).Should().BeEquivalentTo([history]);
    }

    [Fact]
    public async Task RespectActionsAndFullReseedOverridesActionAndTopLevelIds()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var existing = Equipment.NewBuiltIn("Barbell", "Before");
        database.Db.Add(existing);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = Serialize(
            Seed("Barbell", ImportOperation.CreateIfMissing) with { Description = new() { Content = "After" } },
            Seed("New", ImportOperation.Ignore) with { Id = Guid.NewGuid() });
        var standard = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        standard.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Ignored, EntityImportStatus.Ignored);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, SelectAll(standard))).Committed.Should().BeTrue();

        json = Serialize(
            Seed("Barbell", ImportOperation.CreateIfMissing) with { Id = Guid.NewGuid(), Description = new() { Content = "After" } },
            Seed("New", ImportOperation.Ignore) with { Id = Guid.NewGuid() });
        var full = await importer.PreviewAsync(json, SeedExecutionOptions.FullReseed);
        full.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Update, EntityImportStatus.Create);
        full.Items.Should().OnlyContain(item => item.EffectiveAction == ImportOperation.CreateOrUpdate);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.FullReseed, SelectAll(full));
        result.Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var persisted = await database.Db.Equipments.ForFullRead().ToListAsync();
        persisted.Single(entity => entity.Name == "Barbell").Id.Should().Be(existing.Id);
        persisted.Single(entity => entity.Name == "Barbell").Description.GetContent().Should().Be("After");
        full.Items[1].Input!.Id.Should().BeNull();
        (await database.Db.SeedHistory.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("null")]
    public async Task InvalidDocumentReturnsErrorsAndCannotExecute(string json)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(database);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().BeEmpty();
        preview.Errors.Should().NotBeEmpty();
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, ["unknown"]);
        result.Committed.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
        (await database.Db.Equipments.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task InvalidEntriesAndDuplicateIdentitiesAreReportedAndSelectedConflictRejectsEntireBatch()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var existing = Equipment.NewBuiltIn("Existing", "Before");
        var deleted = Equipment.NewBuiltIn("Deleted", Description.None());
        ((IAudited)deleted).MarkDeleted();
        database.Db.AddRange(existing, deleted);
        await database.Db.SaveChangesAsync();
        var duplicateId = Guid.NewGuid();
        var json = $$"""
            [ /* valid */ {"Name":"Valid","Action":"CreateOrUpdate"},
              null,
              {"Name":4},
              {"Name":"","Action":"CreateOrUpdate"},
              {"Name":"Duplicate Name","Action":"CreateOrUpdate"},
              {"Name":"duplicate-name","Action":"CreateOrUpdate"},
              {"Name":"First ID","Id":"{{duplicateId}}"},
              {"Name":"Second ID","Id":"{{duplicateId}}"},
              {"Name":"Existing","Id":"{{Guid.NewGuid()}}","Action":"CreateOrUpdate"},
              {"Name":"Different name","Id":"{{existing.Id.Value}}","Action":"CreateOrUpdate"},
              {"Name":"Restored name","Id":"{{deleted.Id.Value}}","Action":"CreateOrUpdate"},
            ]
            """;
        json = ImportDocumentFixture.WrapDataEntries<EquipmentImportJsonDto>(json);
        var importer = CreateImporter(database);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Select(item => item.Status).Should().Equal(
            EntityImportStatus.Create, EntityImportStatus.Invalid, EntityImportStatus.Invalid, EntityImportStatus.Invalid,
            EntityImportStatus.Conflict, EntityImportStatus.Conflict, EntityImportStatus.Conflict, EntityImportStatus.Conflict,
            EntityImportStatus.Conflict, EntityImportStatus.Update, EntityImportStatus.Conflict);
        preview.Items.Where(item => item.Status is EntityImportStatus.Invalid or EntityImportStatus.Conflict).Should().OnlyContain(item => item.Errors.Count > 0);
        preview.Items.Select(item => item.ItemId).Should().OnlyHaveUniqueItems();

        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default,
            [preview.Items[0].ItemId, preview.Items[4].ItemId]);
        result.Committed.Should().BeFalse();
        result.Items[0].Status.Should().Be(EntityImportStatus.NotExecuted);
        (await database.Db.Equipments.CountAsync()).Should().Be(2);
        (await database.Db.SeedHistory.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task PreviewReportsPersistenceLengthLimitsPerEntry()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(database);
        var json = Serialize(
            Seed(new string('a', 151), ImportOperation.CreateOrUpdate),
            Seed("Long description", ImportOperation.CreateOrUpdate) with { Description = new() { Content = new string('a', 2001) } },
            Seed("Valid", ImportOperation.CreateOrUpdate));

        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Select(item => item.Status).Should().Equal(
            EntityImportStatus.Invalid, EntityImportStatus.Invalid, EntityImportStatus.Create);
        preview.Items[0].Errors.Should().Contain(error => error.Contains("150"));
        preview.Items[1].Errors.Should().Contain(error => error.Contains("2000"));
    }

    [Fact]
    public async Task RevalidationUsesCurrentCatalogAndRejectsSelectionFromDifferentContent()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Bike", ImportOperation.CreateOrUpdate) with { Description = new() { Content = "Up to date" } });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Create);

        var later = Equipment.NewBuiltIn("Bike", "Inserted after preview");
        database.Db.Add(later);
        await database.Db.SaveChangesAsync();
        var stale = await importer.ExecuteAsync(json + " ", SeedExecutionOptions.Default, SelectAll(preview));
        stale.Committed.Should().BeFalse();
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, SelectAll(preview));
        result.Committed.Should().BeFalse();
        var updatedPreview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, SelectAll(updatedPreview));
        result.Committed.Should().BeTrue();
        result.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        result.Items.Single().Resolved!.Equipment.Id.Should().Be(later.Id.Value);
        database.Db.ChangeTracker.Clear();
        (await database.Db.Equipments.ForFullRead().SingleAsync()).Description.GetContent().Should().Be("Up to date");
    }

    [Fact]
    public async Task ConflictingChangeAfterPreviewRejectsBatchBeforeWrites()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(database);
        var suppliedId = Guid.NewGuid();
        var json = Serialize(Seed("New", ImportOperation.CreateOrUpdate), Seed("Bike", ImportOperation.CreateOrUpdate) with { Id = suppliedId });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);

        database.Db.Add(Equipment.NewBuiltIn("Bike", Description.None()));
        await database.Db.SaveChangesAsync();
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, SelectAll(preview));
        result.Committed.Should().BeFalse();
        result.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.NotExecuted, EntityImportStatus.Conflict);
        (await database.Db.Equipments.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task FailedDatabaseWriteRollsBackEntireManualBatch()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await database.Db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER reject_equipment BEFORE INSERT ON "Equipment"
            WHEN NEW."Name" = 'Rejected'
            BEGIN SELECT RAISE(ABORT, 'Test rejection'); END;
            """);
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Accepted", ImportOperation.CreateOrUpdate), Seed("Rejected", ImportOperation.CreateOrUpdate));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Create);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, SelectAll(preview));
        result.Committed.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
        result.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.NotExecuted);
        (await database.Db.Equipments.CountAsync()).Should().Be(0);
        (await database.Db.SeedHistory.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ExistingExportCanBeReimportedWithDestinationIdentityAndOwnerValidation()
    {
        await using var source = await RepositoryTestDatabase.CreateAsync();
        var equipment = Equipment.NewBuiltIn("Barbell", "Weight",
            supportedConfigurationTypes: [EquipmentConfigurationType.Resistance]);
        equipment.AddAlias("BB");
        source.Db.Add(equipment);
        await source.Db.SaveChangesAsync();
        var json = await new EquipmentJsonDataExporter(source.Db).ExportJsonAsync();

        await using var destination = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(destination);
        var defaultPreview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        defaultPreview.Items.Single().Status.Should().Be(EntityImportStatus.Ignored);
        var options = new SeedExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate };
        var preview = await importer.PreviewAsync(json, options);
        var result = await importer.ExecuteAsync(json, options, SelectAll(preview));
        result.Committed.Should().BeTrue();
        var transferred = PRLab.ImportExport.FromJson.Factory.JsonEquipmentImportFactory.Deserialize(await new EquipmentJsonDataExporter(destination.Db).ExportJsonAsync()).Single();
        transferred.Id.Should().NotBe(equipment.Id.Value);
        transferred.Name.Should().Be(equipment.Name);
        transferred.Aliases.Should().Contain("BB");

        var owned = Equipment.NewUserCreated("Owned", Description.None(), User.New("Owner", UserRole.User));
        var ownedDto = EquipmentImportJsonDto.FromEquipment(owned);
        var ownedJson = EntityImportJson.Write(new EntityImportDocument<EquipmentImportJsonDto>(EntityImportJson.Format, EntityImportJson.Version, EntityType.Equipment,
            [new(ownedDto, Operation: ImportOperation.Create, Creation: new EntityCreationPreferences(DataOrigin.UserCreated, ownedDto.OwnerUserId, VisibilityScope.Private))]));
        (await importer.PreviewAsync(ownedJson, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Invalid);
        var ownedPreview = await importer.PreviewAsync(ownedJson, SeedExecutionOptions.FullReseed);
        ownedPreview.Items.Single().Status.Should().Be(EntityImportStatus.Invalid);
        ownedPreview.Items.Single().Errors.Should().NotBeEmpty();
    }

    [Fact]
    public async Task SharedDescriptionUpdateIsRejectedToPreserveUnselectedEntity()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var description = Description.New("Shared");
        var first = Equipment.NewBuiltIn("First", description);
        var second = Equipment.NewBuiltIn("Second", description);
        database.Db.AddRange(first, second);
        await database.Db.SaveChangesAsync();

        var importer = CreateImporter(database);
        var json = Serialize(Seed("First", ImportOperation.CreateOrUpdate) with { Description = new() { Content = "Changed" } });
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, SelectAll(preview))).Committed.Should().BeFalse();
        database.Db.ChangeTracker.Clear();
        (await database.Db.Equipments.ForFullRead().ToListAsync()).Should().OnlyContain(entity => entity.Description.GetContent((string?)null) == "Shared");
    }

    [Fact]
    public async Task RegistrationProvidesManualImporterWithoutConfiguredSeedFiles()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>()
            .UseSqlite(database.Db.Database.GetDbConnection()).Options;
        using var services = new ServiceCollection()
            .AddSingleton(options)
            .AddSingleton<ISystemUserProvider, DevSystemUserProvider>()
            .AddSingleton<IAppLogger>(new PRLabLogger())
            .AddEquipmentInteractiveImport()
            .BuildServiceProvider();
        using var scope = services.CreateScope();
        var importer = scope.ServiceProvider.GetRequiredService<EquipmentInteractiveImport>();
        var result = await importer.PreviewAsync(Serialize(Seed("Equipment", ImportOperation.CreateOrUpdate)), SeedExecutionOptions.Default);
        result.Items.Single().Status.Should().Be(EntityImportStatus.Create);
    }

    private static EquipmentInteractiveImport CreateImporter(RepositoryTestDatabase database)
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>()
            .UseSqlite(database.Db.Database.GetDbConnection()).Options;
        return new EquipmentInteractiveImport(options, new DevSystemUserProvider(), new PRLabLogger());
    }

    private static EquipmentImportJsonDto Seed(string name, ImportOperation action) => new() { Name = name, Action = action };

    private static string Serialize(params EquipmentImportJsonDto[] items) =>
        ImportDocumentFixture.Serialize(items);

    private static string[] SelectAll(EquipmentImportPreview preview) => preview.Items.Select(item => item.ItemId).ToArray();
}
