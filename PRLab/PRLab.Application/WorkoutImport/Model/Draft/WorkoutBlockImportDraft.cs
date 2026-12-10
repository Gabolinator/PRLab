using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutBlockImportDraft
{
    public required string Name { get; init; }

    public WorkoutBlockType? BlockType { get; init; }

    public IntensityLevel? Intensity { get; init; }

    public int RepeatCount { get; init; } = 1;

    public int? RestBetweenRepeatsSeconds { get; init; }

    public IReadOnlyList<WorkoutSegmentImportDraft> Segments { get; init; } = [];
    
    public string? SourceRowReference { get; init; }
    public int? Order { get; init; }

    public static WorkoutBlockImportDraft CreateFromWorkWindowRow(WorkoutImportRowDraft row)
    {
        ArgumentNullException.ThrowIfNull(row);

        var workWindow = row.WorkWindows.Single();
        var segment = new WorkoutSegmentImportDraft
        {
            Name = workWindow.SourceText,
            WorkMode = workWindow.Mode,
            WorkWindowSeconds = workWindow.DurationSeconds,
            Steps = row.Steps
        };

        return CreateFromRow(row, workWindow.SourceText, [segment]);
    }

    public static WorkoutBlockImportDraft CreateFromRow(
        WorkoutImportRowDraft row,
        string name,
        IReadOnlyList<WorkoutSegmentImportDraft> segments,
        int repeatCount = 1)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(segments);
        if (!row.HasSourceReference)
        {
            throw new ArgumentException("A row-derived block requires a source row reference.", nameof(row));
        }

        return new WorkoutBlockImportDraft
        {
            Name = name,
            Order = row.Order,
            SourceRowReference = row.SourceReference,
            BlockType = row.RowSemanticItems.OfType<WorkoutBlockTypeSemantic>().FirstOrDefault()?.Type,
            Intensity = row.RowSemanticItems.OfType<WorkoutIntensitySemantic>().FirstOrDefault()?.Intensity,
            RepeatCount = repeatCount,
            Segments = segments
        };
    }

    public bool IsFromRow(WorkoutImportRowDraft row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return row.MatchesSource(SourceRowReference, Order);
    }
}
