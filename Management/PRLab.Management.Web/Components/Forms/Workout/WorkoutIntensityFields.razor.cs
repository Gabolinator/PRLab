using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutIntensityFields
{
    [Parameter] public TargetIntensity? Value { get; set; }
    [Parameter] public EventCallback<TargetIntensity?> ValueChanged { get; set; }

    private static readonly IntensityMeasureType[] SupportedTypes =
    [
        IntensityMeasureType.Rpe, IntensityMeasureType.HeartRate, IntensityMeasureType.RepsInTheTank,
        IntensityMeasureType.PercentMaxHeartRate, IntensityMeasureType.Pace, IntensityMeasureType.Watts,
        IntensityMeasureType.CaloriesPerHour, IntensityMeasureType.SplitTime, IntensityMeasureType.Zone, IntensityMeasureType.Qualitative
    ];

    private IEnumerable<IntensityMeasureType> Types => Value is { } value
        ? SupportedTypes.Append(value.Type).Distinct() : SupportedTypes;

    private static void ChangeType(TargetIntensity intensity, IntensityMeasureType type)
    {
        intensity.Type = type;
        intensity.Range = null;
        intensity.Level = type == IntensityMeasureType.Qualitative ? Enum.GetValues<IntensityLevel>()[0] : null;
        intensity.PaceTarget = type is IntensityMeasureType.Pace or IntensityMeasureType.SplitTime
            ? new PaceTarget { Duration = TimeSpan.FromMinutes(1) } : null;
        intensity.Value = intensity.Level is null && intensity.PaceTarget is null ? 1 : null;
    }

    private void ChangeRange(TargetIntensity intensity, bool enabled)
    {
        if (enabled)
        {
            var value = intensity.Value ?? 1;
            intensity.Range = new TargetIntensityRange { MinValue = value, MaxValue = value };
            intensity.Value = null;
        }
        else
        {
            intensity.Value = intensity.Range?.MinValue ?? 1;
            intensity.Range = null;
        }
        Notify();
    }
}
