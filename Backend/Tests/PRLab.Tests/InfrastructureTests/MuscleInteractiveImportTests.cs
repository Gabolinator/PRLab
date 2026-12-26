using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Anatomy;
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

using PRLab.ImportExport.FromJson.Dtos.Muscle;

public sealed class MuscleInteractiveImportTests
{
    [Fact]
    public async Task SameBatchAntagonistsRequireBothSelectionsAndRoundTripUnchanged()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var importer = CreateImporter(database);
        var json = Serialize(new MuscleImportJsonDto { Name = "Flexor", Action = ImportOperation.CreateOrUpdate, Antagonists = [new() { Name = "Extensor" }] }, Seed("Extensor"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Errors.Should().BeEmpty();
        preview.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Create, EntityImportStatus.Create);
        (await database.Db.Muscles.CountAsync()).Should().Be(0);
        var rejected = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[0].ItemId]);
        rejected.Committed.Should().BeFalse();
        (await database.Db.Muscles.CountAsync()).Should().Be(0);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, preview.Items.Select(item => item.ItemId).ToArray());
        result.Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Muscles.ForFullRead().WithAliases().ToArrayAsync();
        saved.Should().HaveCount(2);
        saved.Should().OnlyContain(entity => entity.Antagonists.Count == 1);
        var exported = Serialize(saved.Select(MuscleImportJsonDto.FromMuscle).Select(dto => dto with { Action = ImportOperation.CreateOrUpdate }).ToArray());
        var roundTrip = await importer.PreviewAsync(exported, SeedExecutionOptions.Default);
        roundTrip.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Unchanged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PreviewDetectsDescriptionChangesWithoutPersistence(bool changed)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        database.Db.Add(Muscle.New("Existing", null, default, Description.New("Original")));
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = Serialize(Seed("Existing", changed ? "Changed" : "Original"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(changed ? EntityImportStatus.Update : EntityImportStatus.Unchanged);
        (await database.Db.Muscles.ForFullRead().SingleAsync()).Description.GetContent().Should().Be("Original");
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items.Single().ItemId]);
        result.Committed.Should().BeTrue();
    }

    [Fact]
    public async Task ModesConflictsAndUnresolvedReferencesRespectSelectiveExecution()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        database.Db.Add(Muscle.New("Existing", null, default, Description.New("Original")));
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = Serialize(new MuscleImportJsonDto { Name = "Existing", Action = ImportOperation.CreateIfMissing }, new MuscleImportJsonDto { Name = "New", Action = ImportOperation.Ignore });
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Ignored);
        var forced = await importer.PreviewAsync(json, new SeedExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate });
        forced.Items.Select(item => item.Status).Should().Equal(EntityImportStatus.Update, EntityImportStatus.Create);
        var ids = Serialize(new MuscleImportJsonDto { Name = "Existing", Id = Guid.NewGuid(), Action = ImportOperation.CreateOrUpdate });
        (await importer.PreviewAsync(ids, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Update);
        (await importer.PreviewAsync(ids, SeedExecutionOptions.FullReseed)).Items.Single().Status.Should().Be(EntityImportStatus.Update);
        var mixed = Serialize(new MuscleImportJsonDto { Name = "Broken", Action = ImportOperation.CreateOrUpdate, Antagonists = [new() { Name = "Missing" }] }, Seed("Valid"));
        var preview = await importer.PreviewAsync(mixed, SeedExecutionOptions.Default);
        preview.Items[0].Status.Should().Be(EntityImportStatus.Conflict);
        var selected = await importer.ExecuteAsync(mixed, SeedExecutionOptions.Default, [preview.Items[1].ItemId]);
        selected.Committed.Should().BeTrue();
        (await database.Db.Muscles.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ExistingAntagonistUpdatesRequireSelectionAndPreviewBothSides()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        database.Db.AddRange(Muscle.New("First", null, default, Description.New("Same")), Muscle.New("Second", null, default, Description.New("Same")));
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var json = Serialize(Seed("First", "Same") with { Antagonists = [new() { Name = "Second" }] }, Seed("Second", "Same"));
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Update && item.ChangedFields.Contains("Antagonists"));
        preview.Items.Should().OnlyContain(item => item.Resolved!.Entity.Antagonists.Count == 1);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, [preview.Items[0].ItemId])).Committed.Should().BeFalse();
        (await database.Db.Muscles.ForFullRead().ToListAsync()).Should().OnlyContain(entity => entity.Antagonists.Count == 0);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, preview.Items.Select(item => item.ItemId).ToArray())).Committed.Should().BeTrue();
    }

    [Theory]
    [InlineData("[{\"Name\":\"Invalid\",\"Antagonists\":null}]")]
    [InlineData("[{\"Name\":\"Invalid\",\"Antagonists\":[null]}]")]
    [InlineData("[{\"Name\":\"Invalid\",\"Action\":\"CreateOrUpdate\",\"Antagonists\":[{}]}]")]
    public async Task MalformedAntagonistsAreReported(string json)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var preview = await CreateImporter(database).PreviewAsync(ImportDocumentFixture.WrapDataEntries<MuscleImportJsonDto>(json), SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().BeOneOf(EntityImportStatus.Invalid, EntityImportStatus.Conflict);
    }

    private static MuscleInteractiveImport CreateImporter(RepositoryTestDatabase database) =>
        new(new DbContextOptionsBuilder<PRLabPgDBContext>().UseSqlite(database.Db.Database.GetDbConnection()).Options, new DevSystemUserProvider(), new PRLabLogger());
    private static MuscleImportJsonDto Seed(string name, string? description = null) => new() { Name = name, Action = ImportOperation.CreateOrUpdate, Description = new() { Content = description } };
    private static string Serialize(params MuscleImportJsonDto[] items) => ImportDocumentFixture.Serialize(items);
}
