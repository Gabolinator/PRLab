using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Intensity;

namespace PRLab.Tests.DomainTests;

public sealed class TargetIntensityTests
{
    [Fact]
    public void QualitativeIntensityHasOnlyALevel()
    {
        var intensity = TargetIntensity.Qualitative(IntensityLevel.Low);

        Assert.Equal(IntensityMeasureType.Qualitative, intensity.Type);
        Assert.Equal(IntensityLevel.Low, intensity.Level);
        Assert.Null(intensity.Value);
        Assert.Null(intensity.Range);
        Assert.Null(intensity.PaceTarget);
    }

    [Fact]
    public void RejectsUndefinedTypesAndLevels()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TargetIntensity.Qualitative((IntensityLevel)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => TargetIntensity.New((IntensityMeasureType)99, value: 5));
    }

    [Fact]
    public void RejectsMissingAndIncompatibleTargetShapes()
    {
        var range = TargetIntensityRange.New(1, 3);
        var pace = PaceTarget.Per500Meters(TimeSpan.FromMinutes(2));

        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Qualitative));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Qualitative, value: 2));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Qualitative, range: range));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Qualitative, paceTarget: pace));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Qualitative, value: 2, level: IntensityLevel.Low));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Watts, level: IntensityLevel.High));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Watts, value: 200, range: range));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Watts, paceTarget: pace));
        Assert.Throws<ArgumentException>(() => TargetIntensity.New(IntensityMeasureType.Pace, value: 120));
    }

    [Fact]
    public void QuantitativeFactoriesKeepTheirExistingShapes()
    {
        Assert.Equal(0m, TargetIntensity.Rpe(0).Value);
        Assert.Equal(TargetIntensityRange.New(0, 3), TargetIntensity.RpeRange(0, 3).Range);
        Assert.Equal(TargetIntensityRange.New(0, 0), TargetIntensity.RpeRange(0, 0).Range);
        Assert.Equal(125m, TargetIntensity.HeartRate(125).Value);
        Assert.Equal(TargetIntensityRange.New(100, 130), TargetIntensity.HeartRateRange(100, 130).Range);

        var duration = TimeSpan.FromSeconds(120);
        var pace = TargetIntensity.SplitPer500Meters(duration);
        Assert.Equal(IntensityMeasureType.SplitTime, pace.Type);
        Assert.Equal(PaceTarget.Per500Meters(duration), pace.PaceTarget);
        Assert.Throws<ArgumentException>(() => TargetIntensity.PacePerKilometer(TimeSpan.Zero));
    }

    [Fact]
    public void CaloriesPerHourUsesPositiveNumericValuesAndRanges()
    {
        var intensity = TargetIntensity.CaloriesPerHour(650);
        var range = TargetIntensity.CaloriesPerHourRange(600, 650);

        Assert.Equal(IntensityMeasureType.CaloriesPerHour, intensity.Type);
        Assert.Equal(650m, intensity.Value);
        Assert.Null(intensity.Level);
        Assert.Null(intensity.PaceTarget);
        Assert.Equal(IntensityMeasureType.CaloriesPerHour, range.Type);
        Assert.Equal(TargetIntensityRange.New(600, 650), range.Range);

        Assert.Throws<ArgumentException>(() => TargetIntensity.CaloriesPerHour(0));
        Assert.Throws<ArgumentException>(() => TargetIntensity.CaloriesPerHour(-1));
        Assert.Throws<ArgumentException>(() => TargetIntensity.CaloriesPerHourRange(0, 650));
        Assert.Throws<ArgumentException>(() => TargetIntensity.HeartRateRange(0, 120));
        Assert.Throws<ArgumentException>(() => TargetIntensity.WattsRange(0, 200));
    }
}
