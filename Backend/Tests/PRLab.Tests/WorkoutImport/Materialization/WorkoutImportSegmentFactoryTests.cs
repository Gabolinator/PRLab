using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportSegmentFactoryTests
{
    private readonly WorkoutImportSegmentFactory factory = new(
        new WorkoutImportStepFactory(WorkoutImportTestCatalogs.CreateEmpty(), []));

    [Theory]
    [InlineData(WorkMode.FixedWork, null, WorkoutScoreType.Completed)]
    [InlineData(WorkMode.FixedWork, WorkoutScoreType.None, WorkoutScoreType.None)]
    [InlineData(WorkMode.MaxWorkInTime, null, WorkoutScoreType.CompletedRoundsAndExtraReps)]
    [InlineData(WorkMode.MaxWorkInTime, WorkoutScoreType.Calories, WorkoutScoreType.Calories)]
    [InlineData(WorkMode.MaxWorkInTime, WorkoutScoreType.None, WorkoutScoreType.None)]
    public void ResolvesScoringRestAndIntent(WorkMode mode, WorkoutScoreType? prescribedScore, WorkoutScoreType expected)
    {
        var intensity = MeasurementTarget.CaloriesPerHour(650);
        var draft = new WorkoutSegmentImportDraft
        {
            Name = "Fixture",
            WorkMode = mode,
            WorkWindowSeconds = mode == WorkMode.MaxWorkInTime ? 2400 : null,
            WorkIntent = WorkIntent.ForQuality,
            MeasurementTargets = [intensity],
            RestAfterSegmentSeconds = 0,
            ScoreType = prescribedScore
        };

        var segment = factory.CreateSegmentFromDraft(
            WorkoutBlockId.New(), 1, draft, [MeasurementTarget.Qualitative(IntensityLevel.Low)]);

        Assert.Equal(expected, segment.ScoreType);
        Assert.Equal(RestTarget.Fixed(0), segment.RestAfterSegment);
        Assert.Equal(WorkIntent.ForQuality, segment.Intent.WorkIntent);
        Assert.Contains(intensity, segment.Intent.MeasurementTargets);
    }

    [Theory]
    [InlineData(null, null, "positive work window")]
    [InlineData(0, null, "positive work window")]
    [InlineData(-1, null, "positive work window")]
    [InlineData(2400, 60, "incompatible time cap")]
    public void RejectsInvalidAmrapTiming(int? window, int? cap, string expectedMessage)
    {
        var draft = new WorkoutSegmentImportDraft
        {
            Name = "AMRAP fixture",
            WorkMode = WorkMode.MaxWorkInTime,
            WorkWindowSeconds = window,
            TimeCapSeconds = cap
        };

        var issue = Assert.Throws<WorkoutImportMaterializationException>(
            () => factory.CreateSegmentFromDraft(WorkoutBlockId.New(), 1, draft));

        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidSegment, issue.Code);
        Assert.Contains("AMRAP fixture", issue.Message);
        Assert.Contains(expectedMessage, issue.Message);
    }

    [Theory]
    [InlineData(WorkMode.ForTime)]
    [InlineData(WorkMode.ForTimeWithCap)]
    public void PreservesUnsupportedModeFailureBeforeRestMapping(WorkMode mode)
    {
        var draft = new WorkoutSegmentImportDraft
        {
            Name = "Unsupported fixture",
            WorkMode = mode,
            RestAfterSegmentSeconds = -1
        };

        var issue = Assert.Throws<WorkoutImportMaterializationException>(
            () => factory.CreateSegmentFromDraft(WorkoutBlockId.New(), 1, draft));
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Equal($"{mode} segment materialization is not implemented.", issue.Message);
    }
}
