using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Tests.DomainTests;

public sealed class TargetIntensityTests
{
    [Fact]
    public void QualitativeIntensityHasOnlyALevel()
    {
        var intensity = MeasurementTarget.Qualitative(IntensityLevel.Low);

        Assert.Equal(MeasurementType.Qualitative, intensity.Type);
        Assert.Equal(IntensityLevel.Low, intensity.Level);
        Assert.Null(intensity.Value);
        Assert.Null(intensity.Range);
        Assert.Null(intensity.PaceTarget);
    }

    [Fact]
    public void RejectsUndefinedTypesAndLevels()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MeasurementTarget.Qualitative((IntensityLevel)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeasurementTarget.New((MeasurementType)99, value: 5));
    }

    [Fact]
    public void RejectsMissingAndIncompatibleTargetShapes()
    {
        var range = MeasurementTargetRange.New(1, 3);
        var pace = PaceTarget.Per500Meters(TimeSpan.FromMinutes(2));

        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Qualitative));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Qualitative, value: 2));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Qualitative, range: range));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Qualitative, paceTarget: pace));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Qualitative, value: 2, level: IntensityLevel.Low));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Watts, level: IntensityLevel.High));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Watts, value: 200, range: range));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Watts, paceTarget: pace));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Pace, value: 120));
    }

    [Fact]
    public void QuantitativeFactoriesKeepTheirExistingShapes()
    {
        Assert.Equal(0m, MeasurementTarget.Rpe(0).Value);
        Assert.Equal(MeasurementTargetRange.New(0, 3), MeasurementTarget.RpeRange(0, 3).Range);
        Assert.Equal(MeasurementTargetRange.New(0, 0), MeasurementTarget.RpeRange(0, 0).Range);
        Assert.Equal(125m, MeasurementTarget.HeartRate(125).Value);
        Assert.Equal(MeasurementTargetRange.New(100, 130), MeasurementTarget.HeartRateRange(100, 130).Range);

        var duration = TimeSpan.FromSeconds(120);
        var pace = MeasurementTarget.SplitPer500Meters(duration);
        Assert.Equal(MeasurementType.Pace, pace.Type);
        Assert.Equal(PaceTarget.Per500Meters(duration), pace.PaceTarget);
        Assert.Throws<ArgumentException>(() => MeasurementTarget.PacePerKilometer(TimeSpan.Zero));
    }

    [Fact]
    public void CaloriesPerHourUsesPositiveNumericValuesAndRanges()
    {
        var intensity = MeasurementTarget.CaloriesPerHour(650);
        var range = MeasurementTarget.CaloriesPerHourRange(600, 650);

        Assert.Equal(MeasurementType.CaloriesPerHour, intensity.Type);
        Assert.Equal(650m, intensity.Value);
        Assert.Null(intensity.Level);
        Assert.Null(intensity.PaceTarget);
        Assert.Equal(MeasurementType.CaloriesPerHour, range.Type);
        Assert.Equal(MeasurementTargetRange.New(600, 650), range.Range);

        Assert.Throws<ArgumentException>(() => MeasurementTarget.CaloriesPerHour(0));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.CaloriesPerHour(-1));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.CaloriesPerHourRange(0, 650));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.HeartRateRange(0, 120));
        Assert.Throws<ArgumentException>(() => MeasurementTarget.WattsRange(0, 200));
    }
}
