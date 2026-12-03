using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription;

namespace PRLab.Tests.InfrastructureTests;

public sealed class WorkoutIntensityPersistenceTests
{
    [Fact]
    public void PostgreSqlModelAddsOneIntensityColumnAndKeepsStepIntensitiesInJson()
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>()
            .UseNpgsql("Host=localhost;Database=unused_model_inspection")
            .Options;
        using var db = new PRLabPgDBContext(options);
        var model = db.GetService<IDesignTimeModel>().Model;
        var intensityMappings =
            model.GetEntityTypes()
                .Where(entity => entity.ClrType == typeof(TargetIntensity))
                .ToList();

        Assert.Equal(3, intensityMappings.Count);
        Assert.All(intensityMappings, entity =>
            Assert.True(entity.FindProperty(nameof(TargetIntensity.Level))!.IsNullable));
        Assert.Equal(2, intensityMappings.Count(entity => entity.IsMappedToJson()));

        var relationalModel = model.GetRelationalModel();
        var segmentTable = relationalModel.FindTable("WorkoutBlockSegment", "public")!;
        var stepTable = relationalModel.FindTable("WorkoutBlockSegmentStep", "public")!;

        Assert.True(segmentTable.FindColumn("IntentTargetIntensityLevel")!.IsNullable);
        Assert.NotNull(stepTable.FindColumn("Prescription"));
        Assert.DoesNotContain(stepTable.Columns, column => column.Name.Contains("Intensity", StringComparison.Ordinal));
    }

    [Fact]
    public void SplitAnyhowUsesTheExistingOptionalPartitionRestJsonMapping()
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>()
            .UseNpgsql("Host=localhost;Database=unused_model_inspection")
            .Options;
        using var db = new PRLabPgDBContext(options);
        var model = db.GetService<IDesignTimeModel>().Model;

        var partition = Assert.Single(
            model.GetEntityTypes(),
            entity => entity.ClrType == typeof(WorkPartitionPrescription));
        var rest = partition.FindNavigation(nameof(WorkPartitionPrescription.RestBetweenRepeats))!;
        Assert.True(partition.IsMappedToJson());
        Assert.False(rest.ForeignKey.IsRequiredDependent);
        Assert.True(rest.TargetEntityType.IsMappedToJson());
        Assert.NotNull(rest.TargetEntityType.FindProperty(nameof(RestTarget.Seconds)));
        Assert.NotNull(rest.TargetEntityType.FindProperty(nameof(RestTarget.Policy)));
    }

    [Fact]
    public async Task PersistsSegmentStepAndRepeatIntensitiesTogether()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var segmentIntensity = TargetIntensity.Qualitative(IntensityLevel.Low);
        var bikeIntensity = TargetIntensity.CaloriesPerHour(650);
        var skiIntensity = TargetIntensity.CaloriesPerHour(600);
        var repeatIntensity = TargetIntensity.Qualitative(IntensityLevel.Moderate);

        var block = WorkoutBlock.NewBuiltIn("Metcon", WorkoutBlockType.Metcon);
        var segment = WorkoutBlockSegment.MaxWorkInTime(
            block.Id,
            "AMRAP",
            1,
            TimeSpan.FromMinutes(40),
            WorkoutScoreType.CompletedRoundsAndExtraReps,
            targetIntensity: segmentIntensity);
        var bike = Exercise.NewBuiltIn("C2 Bike", "Stationary bike");
        var ski = Exercise.NewBuiltIn("Ski Erg", "Indoor ski trainer");
        var bikePrescription = WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForCalories(30),
            intentOverride: WorkIntentPrescription.New(WorkIntent.Normal, bikeIntensity),
            partition: WorkPartitionPrescription.VariableRepeats(
                [WorkRepeatPrescription.New(1, targetIntensity: repeatIntensity)]));
        var skiPrescription = WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForCalories(20),
            intentOverride: WorkIntentPrescription.New(WorkIntent.Normal, skiIntensity));

        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, bike, 1, bikePrescription));
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, ski, 2, skiPrescription));
        block.AddSegment(segment);
        block.AddSegment(WorkoutBlockSegment.FixedWork(block.Id, "Cooldown", 2, WorkIntent.Normal));
        database.Db.WorkoutBlocks.Add(block);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var storedBlock = await database.Db.WorkoutBlocks
            .Include(candidate => candidate.Segments)
            .ThenInclude(candidate => candidate.Steps)
            .SingleAsync(candidate => candidate.Id == block.Id);

        var storedSegment = storedBlock.Segments.First();
        Assert.Equal(segmentIntensity, storedSegment.Intent.TargetIntensity);
        Assert.Null(storedBlock.Segments.Last().Intent.TargetIntensity);
        Assert.Equal(
            new[] { bikeIntensity, skiIntensity },
            storedSegment.Steps.Select(step => step.Prescription?.IntentOverride?.TargetIntensity));
        Assert.Equal(
            repeatIntensity,
            Assert.Single(storedSegment.Steps.First().Prescription!.Partition!.RepeatDetails).TargetIntensity);
    }

    [Fact]
    public void SeedJsonRoundTripsNewAndExistingIntensityShapes()
    {
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        TargetIntensity[] intensities =
        [
            TargetIntensity.Qualitative(IntensityLevel.Low),
            TargetIntensity.CaloriesPerHour(650.5m),
            TargetIntensity.CaloriesPerHourRange(600, 650),
            TargetIntensity.HeartRate(130),
            TargetIntensity.RpeRange(0, 3),
            TargetIntensity.PacePerKilometer(TimeSpan.FromMinutes(5)),
            TargetIntensity.SplitPer500Meters(TimeSpan.FromMinutes(2))
        ];

        foreach (var intensity in intensities)
        {
            var dto = TargetIntensitySeedJsonDto.FromTargetIntensity(intensity);
            var json = JsonSerializer.Serialize(dto, options);
            var restored = JsonSerializer.Deserialize<TargetIntensitySeedJsonDto>(json, options)!;

            Assert.Equal(intensity, restored.ToTargetIntensity());
        }

        const string legacyJson = """{"Type":"Watts","Value":200}""";
        var legacy = JsonSerializer.Deserialize<TargetIntensitySeedJsonDto>(legacyJson, options)!;
        Assert.Equal(TargetIntensity.Watts(200), legacy.ToTargetIntensity());
    }
}
