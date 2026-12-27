using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutWorkPartitionImportDraft
{
    public required WorkPartitionStrategy Strategy { get; init; }
    public int? RepeatCount { get; init; }
    public IReadOnlyList<WorkoutWorkRepeatImportDraft> RepeatDetails { get; init; } = [];
    public WorkoutRestImportDraft? RestBetweenRepeats { get; init; }
}

public sealed record WorkoutWorkRepeatImportDraft
{
    public WorkoutWorkImportDraft? Work { get; init; }
    public WorkoutLoadImportDraft? Load { get; init; }
    public IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementTarget> MeasurementTargets { get; init; } = [];
    public WorkoutRestImportDraft? RestAfterRepeat { get; init; }
    public string? Notes { get; init; }
}
