using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using DomainPaceTarget = PRLab.Domain.Model.Value.Prescription.Intensity.PaceTarget;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record TargetIntensityImportJsonDto
{
    public IntensityMeasureType Type { get; init; }

    public decimal? Value { get; init; }

    public TargetIntensityRangeImportJsonDto? Range { get; init; }

    public PaceTargetImportJsonDto? PaceTarget { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IntensityLevel? Level { get; init; }

    public static TargetIntensityImportJsonDto? FromTargetIntensity(
        TargetIntensity? targetIntensity)
    {
        if (targetIntensity is null)
        {
            return null;
        }

        return new TargetIntensityImportJsonDto
        {
            Type = targetIntensity.Type,
            Value = targetIntensity.Value,
            Range = TargetIntensityRangeImportJsonDto.FromRange(targetIntensity.Range),
            PaceTarget = PaceTargetImportJsonDto.FromPaceTarget(targetIntensity.PaceTarget),
            Level = targetIntensity.Level
        };
    }

    public TargetIntensity ToTargetIntensity()
    {
        var range = Range is { } rangeDto
            ? TargetIntensityRange.New(rangeDto.MinValue, rangeDto.MaxValue)
            : null;
        var pace = PaceTarget is { } paceDto
            ? DomainPaceTarget.New(paceDto.Unit, paceDto.Duration)
            : null;

        return TargetIntensity.New(
            Type,
            Value,
            range,
            pace,
            Level);
    }
}
