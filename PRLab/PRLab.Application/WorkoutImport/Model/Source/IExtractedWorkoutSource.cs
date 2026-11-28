using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Source;

public interface IExtractedWorkoutSource
{
    WorkoutImportSourceType SourceType { get; }

    string? SourceName { get; }

    string NormalizedText { get; }
}