using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.WorkoutImport.Model.Source;

public interface IExtractedWorkoutSource
{
    ImportSourceType SourceType { get; }

    string? SourceName { get; }

    string NormalizedText { get; }
}