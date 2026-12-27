using System.Text.Json;
using PRLab.API.DTO.Shared.Serialization;
using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.Mapper.Management.WorkoutMappers;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.APITests;

public sealed class WorkoutIntensityApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = ApiTestJson.Options;

    [Fact]
    public async Task WorkoutBlockPostAndGetKeepSegmentAndStepIntensities()
    {
        var segmentIntensity = MeasurementTarget.Qualitative(IntensityLevel.Low);
        var stepIntensity = MeasurementTarget.CaloriesPerHour(650);
        var repeatIntensity = MeasurementTarget.RpeRange(0, 3);
        var movement = Movement.NewBuiltIn(
            "C2 Bike",
            MovementCategory.NewBuiltIn("Conditioning", "Conditioning movements.", BaseMovementCategory.Resistance),
            Description.New("Stationary bike"),
            WorkTargetType.Calories,
            MovementLaterality.Bilateral);
        var equipment = Equipment.NewBuiltIn("Bike", Description.None());
        var equipmentId = equipment.Id;
        var exercise = Exercise.FromMovementBuiltIn(
            movement,
            30,
            WorkTargetType.Calories,
            executionDetails: RepExecutionDetails.New(eccentric: RepPhaseExecutionDetails.New(durationSeconds: 2)),
            equipmentConfigurations: [EquipmentConfiguration.New(equipmentId, usage: EquipmentUsage.On)]);
        exercise.ChangeDescription("Vélo stationnaire", LocalizationHelper.Language.FR);
        await using var database = await RepositoryTestDatabase.CreateAsync();
        database.Db.AddRange(movement, equipment, exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var loadedExercise = Assert.IsType<Exercise>(
            await new ExerciseRepository(database.Db).GetByIdAsync(exercise.Id, CancellationToken.None));
        var prescription = WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForCalories(30),
            intentOverride: WorkIntentPrescription.New(WorkIntent.Normal, [stepIntensity]),
            partition: WorkPartitionPrescription.VariableRepeats(
                [WorkRepeatPrescription.New(1, measurementOverrides: [MeasurementOverride.Replace(repeatIntensity)])]));
        var payload = new WorkoutBlockPostDTO
        {
            Name = "Metcon",
            BlockType = WorkoutBlockType.Metcon,
            RepeatPrescription = BlockRepeatPrescription.Once(),
            Segments =
            [
                new()
                {
                    Name = "AMRAP",
                    Sequence = 1,
                    WorkMode = WorkMode.MaxWorkInTime,
                    ScoreType = WorkoutScoreType.CompletedRoundsAndExtraReps,
                    TimeConstraint = TimeConstraint.Window(TimeSpan.FromMinutes(40)),
                    Intent = WorkIntentPrescription.New(WorkIntent.Normal, [segmentIntensity]),
                    Steps =
                    [
                        new()
                        {
                            Sequence = 2,
                            StepKind = WorkoutStepKind.Instruction,
                            Notes = "Record your score"
                        },
                        new()
                        {
                            Sequence = 1,
                            StepKind = WorkoutStepKind.Exercise,
                            ExerciseId = exercise.Id,
                            Prescription = prescription
                        }
                    ]
                }
            ]
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<WorkoutBlockPostDTO>(json, JsonOptions)!;
        var block = WorkoutBlockMapper.ToEntity(deserialized, User.Admin());
        var segment = Assert.Single(block.Segments);
        var step = Assert.Single(segment.Steps, item => item.StepKind == WorkoutStepKind.Exercise);

        Assert.Equal(segmentIntensity, segment.Intent.MeasurementTargets.Single());
        Assert.Equal(stepIntensity, step.Prescription?.MeasurementOverrides.Single().Target);
        Assert.Equal(repeatIntensity, Assert.Single(step.Prescription!.Partition!.RepeatDetails).MeasurementOverrides.Single().Target);
        Assert.Equal(WorkTarget.ForCalories(30), step.Prescription.WorkTarget);

        segment.RemoveStep(step.Id);
        segment.AddFirst(step with { Exercise = loadedExercise });
        var mapped = WorkoutBlockSegmentMapper.ToGetDTO(segment, LocalizationHelper.Language.FR);
        Assert.Equal([1, 2], mapped.Steps.Select(item => item.Sequence));
        Assert.Null(mapped.Steps[1].Exercise);
        Assert.Null(mapped.Steps[1].Prescription);
        Assert.Same(step.Prescription, mapped.Steps[0].Prescription);
        var response = JsonSerializer.Serialize(mapped, JsonOptions);
        using var responseJson = JsonDocument.Parse(response);
        var responseSegment = responseJson.RootElement;
        var responseExercise = responseSegment.GetProperty("steps")[0].GetProperty("exercise");
        Assert.Equal("Vélo stationnaire", responseExercise.GetProperty("description").GetProperty("content").GetString());
        var responseBlock = responseExercise.GetProperty("blocks")[0];
        Assert.Equal(2, responseBlock.GetProperty("executionDetails").GetProperty("eccentric").GetProperty("durationSeconds").GetInt32());
        Assert.Equal(JsonValueKind.Null, responseBlock.GetProperty("executionDetails").GetProperty("concentric").ValueKind);
        Assert.Equal(equipmentId.Value, responseBlock.GetProperty("equipmentConfigurations")[0]
            .GetProperty("equipmentId").GetGuid());
        var level = responseSegment.GetProperty("intent").GetProperty("measurementTargets")[0].GetProperty("level");
        var rate = responseSegment.GetProperty("steps")[0].GetProperty("prescription")
            .GetProperty("measurementOverrides")[0].GetProperty("target");

        Assert.Equal(nameof(IntensityLevel.Low), level.GetString());
        Assert.Equal(nameof(MeasurementType.CaloriesPerHour), rate.GetProperty("type").GetString());
        Assert.Equal(650m, rate.GetProperty("value").GetDecimal());
        Assert.False(rate.TryGetProperty("level", out _));
    }

    [Fact]
    public void WorkoutBlockPostAndGetKeepSplitAnyhowRest()
    {
        var exercise = Exercise.NewBuiltIn("Pull Up", "Pull-up");
        var rest = RestTarget.AtLeast(120);
        var input = new WorkoutBlockPostDTO
        {
            Name = "Pull ups",
            BlockType = WorkoutBlockType.Custom,
            RepeatPrescription = BlockRepeatPrescription.Once(),
            Segments =
            [
                new()
                {
                    Name = "Pull ups",
                    Sequence = 1,
                    WorkMode = WorkMode.FixedWork,
                    ScoreType = WorkoutScoreType.Completed,
                    Intent = WorkIntentPrescription.Normal(),
                    Steps =
                    [
                        new()
                        {
                            Sequence = 1,
                            StepKind = WorkoutStepKind.Exercise,
                            ExerciseId = exercise.Id,
                            Prescription = WorkoutStepPrescription.New(
                                workTarget: WorkTarget.ForReps(25),
                                loadTarget: LoadTarget.ExternalLoad(0, LoadUnit.Kilogram),
                                partition: WorkPartitionPrescription.SplitAnyhow(rest))
                        }
                    ]
                }
            ]
        };

        var post = JsonSerializer.Deserialize<WorkoutBlockPostDTO>(JsonSerializer.Serialize(input, JsonOptions), JsonOptions)!;
        var segment = Assert.Single(WorkoutBlockMapper.ToEntity(post, User.Admin()).Segments);
        var step = Assert.Single(segment.Steps);
        Assert.Equal(rest, step.Prescription!.Partition!.RestBetweenRepeats);
        Assert.Equal(LoadTarget.ExternalLoad(0, LoadUnit.Kilogram), step.Prescription.LoadTarget);

        segment.RemoveStep(step.Id);
        segment.AddStep(step with { Exercise = exercise });
        using var response = JsonDocument.Parse(JsonSerializer.Serialize(WorkoutBlockSegmentMapper.ToGetDTO(segment), JsonOptions));
        var restJson = response.RootElement.GetProperty("steps")[0].GetProperty("prescription")
            .GetProperty("partition").GetProperty("restBetweenRepeats");
        Assert.Equal(nameof(RestPolicy.AtLeast), restJson.GetProperty("policy").GetString());
        Assert.Equal(120, restJson.GetProperty("seconds").GetInt32());
    }

    [Theory]
    [InlineData("""{"type":"Qualitative"}""")]
    [InlineData("""{"type":"Qualitative","level":0}""")]
    [InlineData("""{"type":"Qualitative","level":"Low","value":2}""")]
    [InlineData("""{"type":"CaloriesPerHour","value":650,"level":"Low"}""")]
    public void RejectsInvalidIntensityPayloads(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementTarget>(json, JsonOptions));
    }

    [Fact]
    public void ExistingPacePayloadKeepsItsShape()
    {
        const string json = """{"type":"Pace","paceTarget":{"unit":"PerKilometer","duration":"PT5M"}}""";

        var intensity = JsonSerializer.Deserialize<MeasurementTarget>(json, JsonOptions);

        Assert.Equal(MeasurementTarget.PacePerKilometer(TimeSpan.FromMinutes(5)), intensity);
    }
}
