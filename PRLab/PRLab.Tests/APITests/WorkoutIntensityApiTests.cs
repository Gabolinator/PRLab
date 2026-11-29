using System.Text.Json;
using PRLab.API.DTO.Workout;
using PRLab.API.DTO.Workout.WorkoutBlock;
using PRLab.API.Mapper.WorkoutMappers;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Tests.APITests;

public sealed class WorkoutIntensityApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new TargetIntensityJsonConverter() }
    };

    [Fact]
    public void WorkoutBlockPostAndGetKeepSegmentAndStepIntensities()
    {
        var segmentIntensity = TargetIntensity.Qualitative(IntensityLevel.Low);
        var stepIntensity = TargetIntensity.CaloriesPerHour(650);
        var repeatIntensity = TargetIntensity.RpeRange(0, 3);
        var exercise = Exercise.NewBuiltIn("C2 Bike", "Stationary bike");
        var prescription = WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForCalories(30),
            intentOverride: WorkIntentPrescription.New(WorkIntent.Normal, stepIntensity),
            partition: WorkPartitionPrescription.VariableRepeats(
                [WorkRepeatPrescription.New(1, targetIntensity: repeatIntensity)]));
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
                    Intent = WorkIntentPrescription.New(WorkIntent.Normal, segmentIntensity),
                    Steps =
                    [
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
        var step = Assert.Single(segment.Steps);

        Assert.Equal(segmentIntensity, segment.Intent.TargetIntensity);
        Assert.Equal(stepIntensity, step.Prescription?.IntentOverride?.TargetIntensity);
        Assert.Equal(repeatIntensity, Assert.Single(step.Prescription!.Partition!.RepeatDetails).TargetIntensity);
        Assert.Equal(WorkTarget.ForCalories(30), step.Prescription.WorkTarget);

        segment.RemoveStep(step.Id);
        segment.AddStep(step with { Exercise = exercise });
        var response = JsonSerializer.Serialize(WorkoutBlockSegmentMapper.ToGetDTO(segment), JsonOptions);
        using var responseJson = JsonDocument.Parse(response);
        var responseSegment = responseJson.RootElement;
        var level = responseSegment.GetProperty("intent").GetProperty("targetIntensity").GetProperty("level");
        var rate = responseSegment.GetProperty("steps")[0].GetProperty("prescription")
            .GetProperty("intentOverride").GetProperty("targetIntensity");

        Assert.Equal((int)IntensityLevel.Low, level.GetInt32());
        Assert.Equal((int)IntensityMeasureType.CaloriesPerHour, rate.GetProperty("type").GetInt32());
        Assert.Equal(650m, rate.GetProperty("value").GetDecimal());
        Assert.False(rate.TryGetProperty("level", out _));
    }

    [Theory]
    [InlineData("""{"type":13}""")]
    [InlineData("""{"type":13,"level":0}""")]
    [InlineData("""{"type":13,"level":2,"value":2}""")]
    [InlineData("""{"type":8,"value":650,"level":2}""")]
    public void RejectsInvalidIntensityPayloads(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TargetIntensity>(json, JsonOptions));
    }

    [Fact]
    public void ExistingPacePayloadKeepsItsShape()
    {
        const string json = """{"type":5,"paceTarget":{"unit":0,"duration":"00:05:00"}}""";

        var intensity = JsonSerializer.Deserialize<TargetIntensity>(json, JsonOptions);

        Assert.Equal(TargetIntensity.PacePerKilometer(TimeSpan.FromMinutes(5)), intensity);
    }
}
