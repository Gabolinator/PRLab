using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Prescription.Intensity;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutRateImportDraft
{
    public required decimal Value { get; init; }

    public required WorkoutRateMetric Metric { get; init; }

    public required WorkoutRatePeriod Period { get; init; }

    public static WorkoutRateImportDraft FromSemantic(WorkoutCalorieRateSemantic rate) =>
        new() { Value = rate.CaloriesPerHour, Metric = WorkoutRateMetric.Calories, Period = WorkoutRatePeriod.Hour };

    public TargetIntensity ToTargetIntensity() =>
        (Metric, Period) switch
        {
            (WorkoutRateMetric.Calories, WorkoutRatePeriod.Hour) => TargetIntensity.CaloriesPerHour(Value),
            _ => throw new NotSupportedException($"Workout rate {Value} ({Metric} per {Period}) has no supported intensity mapping.")
        };
}
