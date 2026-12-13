using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.API.Mapper.WorkoutMappers;
using PRLab.Application.Utilities;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Model.Value.Update;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.WorkoutImport;

public sealed class ImportProvenanceTests
{
    [Fact]
    public void NormalizesProvenanceAndCreatesIndependentSourceItems()
    {
        var instant = new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.FromHours(1));
        var common = ImportProvenance.New(ImportSourceType.File, instant, " coach.xlsx ", " ", " profile ");

        var first = common.WithSourceItem(" 2026-11-25 ", " ABC ");
        var second = common.WithSourceItem(" 2026-11-27 ", " ");

        Assert.Equal(ImportSourceType.File, common.SourceType);
        Assert.Equal("coach.xlsx", common.SourceName);
        Assert.Null(common.SourceIdentifier);
        Assert.Equal("profile", common.ImportProfile);
        Assert.Equal(instant.ToUniversalTime(), common.ImportedAt);
        Assert.Equal(TimeSpan.Zero, common.ImportedAt.Offset);
        Assert.Null(common.SourceItemIdentifier);
        Assert.Null(common.ContentFingerprint);
        Assert.Equal("2026-11-25", first.SourceItemIdentifier);
        Assert.Equal("ABC", first.ContentFingerprint);
        Assert.Equal("2026-11-27", second.SourceItemIdentifier);
        Assert.Null(second.ContentFingerprint);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public void RejectsUndefinedSourceTypes(int sourceType)
    {
        var clock = new WorkoutImportTestClock();
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ImportProvenance.New((ImportSourceType)sourceType, clock.UtcNow));
    }

    [Fact]
    public void RejectsMissingTimestampAndRequiresProvenanceForNewImports()
    {
        Assert.Throws<ArgumentException>(() => ImportProvenance.New(ImportSourceType.File, default));
        Assert.Throws<ArgumentNullException>(
            () => Workout.NewImported("Imported", Description.None(), User.Admin(), null!));
        Assert.Null(Workout.NewBuiltIn("Built in", "Description").Provenance);
    }

    [Fact]
    public void HashesUtf8ContentWithSha256()
    {
        Assert.Equal(
            "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
            ContentFingerprintCalculator.Calculate("abc"));
        Assert.Equal(
            "4A99557E4033C3539DE2EB65472017CAD5F9557F7A0625A09F1C3F6E2BA69C4C",
            ContentFingerprintCalculator.Calculate("é"));
    }

    [Fact]
    public async Task MaterializesIndependentProvenanceAndPreservesItAcrossUpdateAndRehydration()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var user = User.Admin();
        var common = ImportProvenance.New(
            ImportSourceType.Text, new WorkoutImportTestClock().UtcNow, "Coach", "source-1", "profile");
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var firstDraft = new WorkoutImportDraft
        {
            Name = "First",
            SourceItemIdentifier = "item-1",
            SourceItemDate = new DateOnly(2026, 11, 25),
            ContentFingerprint = ContentFingerprintCalculator.Calculate("first")
        };
        var secondDraft = firstDraft with
        {
            Name = "Second",
            SourceItemIdentifier = "item-2",
            SourceItemDate = null,
            ContentFingerprint = ContentFingerprintCalculator.Calculate("second")
        };

        var firstResult = await materializer.MaterializeAsync(firstDraft, user, catalogs, common);
        var secondResult = await materializer.MaterializeAsync(secondDraft, user, catalogs, common);

        var first = Assert.IsType<Workout>(firstResult.MaterializedWorkout);
        var second = Assert.IsType<Workout>(secondResult.MaterializedWorkout);
        var firstExpected = common.WithSourceItem(firstDraft.SourceItemIdentifier, firstDraft.ContentFingerprint, firstDraft.SourceItemDate);
        Assert.Equal(firstExpected, first.Provenance);
        Assert.Equal(common.WithSourceItem(secondDraft.SourceItemIdentifier, secondDraft.ContentFingerprint), second.Provenance);
        Assert.Null(common.SourceItemIdentifier);
        Assert.Null(common.SourceItemDate);
        Assert.Null(common.ContentFingerprint);

        var originalProvenance = first.Provenance;
        Assert.True(first.Update(new WorkoutUpdate { Name = "Updated", UpdatedBy = user }));
        Assert.Same(originalProvenance, first.Provenance);
        var builtIn = Workout.NewBuiltIn("Built in", "Description");
        db.AddRange(first, builtIn);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.Workouts.Include(workout => workout.Description).SingleAsync(workout => workout.Id == first.Id);
        Assert.Equal(firstExpected, stored.Provenance);
        Assert.Null((await db.Workouts.SingleAsync(workout => workout.Id == builtIn.Id)).Provenance);
        Assert.Equal(firstExpected.ContentFingerprint, WorkoutMapper.ToGetDTO(stored).Provenance?.ContentFingerprint);
        Assert.Equal(firstExpected.SourceItemDate, WorkoutMapper.ToGetDTO(stored).Provenance?.SourceItemDate);
        var json = JsonSerializer.Serialize(WorkoutSeedJsonDto.FromWorkout(stored));
        var seedProvenance = Assert.IsType<WorkoutImportProvenanceSeedJsonDto>(
            JsonSerializer.Deserialize<WorkoutSeedJsonDto>(json)?.Provenance);
        Assert.Equal(firstExpected.SourceIdentifier, seedProvenance.SourceIdentifier);
        Assert.Equal(firstExpected.ContentFingerprint, seedProvenance.ContentFingerprint);
        Assert.Equal(firstExpected.SourceItemDate, seedProvenance.SourceItemDate);
    }
}
