using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Domain.Model.Value.Provenance;

namespace PRLab.Application.WorkoutImport.Result;

public sealed record WorkoutImportResult
{
    public required ImportProvenance ImportProvenance { get; init; }
    public required IExtractedWorkoutSource ExtractedSource { get; init; }

    public required IReadOnlyList<WorkoutImportDraft> Drafts { get; init; }

    public required WorkoutImportValidationResult Validation { get; init; }
}
