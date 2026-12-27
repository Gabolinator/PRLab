using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutSegmentImportDraft
{
    public required string Name { get; init; }

    public WorkMode? WorkMode { get; init; }

    public WorkoutScoreType? ScoreType { get; init; }

    public int? TimeCapSeconds { get; init; }

    public int? WorkWindowSeconds { get; init; }

    public int? IntervalSeconds { get; init; }

    public IntervalScope? IntervalScope { get; init; }

    public int? RestAfterSegmentSeconds { get; init; }
    
    public WorkIntent? WorkIntent { get; init; }

    public IReadOnlyList<WorkoutStepImportDraft> Steps { get; init; } = [];
    
    public int? Order { get; init; }
    
    public IReadOnlyList<MeasurementTarget> MeasurementTargets { get; init; } = [];
}
