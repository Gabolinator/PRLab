using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Model.Validation;

namespace PRLab.Application.WorkoutImport.Result;

public sealed record WorkoutImportResult
{
    public required IExtractedWorkoutSource ExtractedSource { get; init; }

    public required IReadOnlyList<WorkoutImportDraft> Drafts { get; init; }

    public required WorkoutImportValidationResult Validation { get; init; }
}
