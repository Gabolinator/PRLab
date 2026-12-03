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

    public static WorkoutBlockImportDraft CreateFromRow(WorkoutImportRowDraft row)
    {
        var workWindow = row.WorkWindows.Single();
        var segment = new WorkoutSegmentImportDraft
        {
            Name = workWindow.SourceText,
            WorkMode = workWindow.Mode,
            WorkWindowSeconds = workWindow.DurationSeconds,
            Steps = row.Steps
        };

        return new WorkoutBlockImportDraft
        {
            Name = workWindow.SourceText,
            Order = row.Order,
            SourceRowReference = row.SourceReference,
            BlockType = row.RowSemanticItems.OfType<WorkoutBlockTypeSemantic>().FirstOrDefault()?.Type,
            Intensity = row.RowSemanticItems.OfType<WorkoutIntensitySemantic>().FirstOrDefault()?.Intensity,
            Segments = [segment]
        };
    }
}
