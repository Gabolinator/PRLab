using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutCadenceImportDraft
{
    public required WorkoutCadenceType Type { get; init; }

    public int? IntervalSeconds { get; init; }

    public bool HasFixedIntervalInformation =>
        IntervalSeconds.HasValue || Type.HasFlag(WorkoutCadenceType.FixedInterval);

    public static WorkoutCadenceImportDraft? Create(int? intervalSeconds, bool selfPaced)
    {
        var type = intervalSeconds.HasValue ? WorkoutCadenceType.FixedInterval : WorkoutCadenceType.None;
        if (selfPaced)
        {
            type |= WorkoutCadenceType.SelfPaced;
        }

        return type == WorkoutCadenceType.None
            ? null
            : new WorkoutCadenceImportDraft { Type = type, IntervalSeconds = intervalSeconds };
    }
}
