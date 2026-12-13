using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;

public sealed record ExtractedExcelWorkoutSource : IExtractedWorkoutSource
{
    public required ImportSourceType SourceType { get; init; }

    public string? SourceName { get; init; }

    public required string NormalizedText { get; init; }

    public IReadOnlyList<ExtractedWorkoutSheet> Sheets { get; init; } = [];

    public IReadOnlyDictionary<string, string> Metadata { get; init; }
        = new Dictionary<string, string>();
}