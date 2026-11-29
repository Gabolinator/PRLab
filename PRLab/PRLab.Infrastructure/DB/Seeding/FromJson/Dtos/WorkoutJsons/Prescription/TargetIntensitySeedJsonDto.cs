using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using DomainPaceTarget = PRLab.Domain.Model.Value.Prescription.Intensity.PaceTarget;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record TargetIntensitySeedJsonDto
{
    public IntensityMeasureType Type { get; init; }

    public decimal? Value { get; init; }

    public TargetIntensityRangeSeedJsonDto? Range { get; init; }

    public PaceTargetSeedJsonDto? PaceTarget { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IntensityLevel? Level { get; init; }

    public static TargetIntensitySeedJsonDto? FromTargetIntensity(
        TargetIntensity? targetIntensity)
    {
        if (targetIntensity is null)
        {
            return null;
        }

        return new TargetIntensitySeedJsonDto
        {
            Type = targetIntensity.Type,
            Value = targetIntensity.Value,
            Range = TargetIntensityRangeSeedJsonDto.FromRange(targetIntensity.Range),
            PaceTarget = PaceTargetSeedJsonDto.FromPaceTarget(targetIntensity.PaceTarget),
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
