using System.Text.Json;
using PRLab.API.DTO.Shared.Serialization;
using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.Mapper.Management.WorkoutMappers;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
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
        Assert.Equal((int)RestPolicy.AtLeast, restJson.GetProperty("policy").GetInt32());
        Assert.Equal(120, restJson.GetProperty("seconds").GetInt32());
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
