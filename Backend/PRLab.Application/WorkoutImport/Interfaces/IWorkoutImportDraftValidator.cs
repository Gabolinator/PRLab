using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Validation;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportDraftValidator
{
    Task<WorkoutImportValidationResult> ValidateAsync(
        IReadOnlyList<WorkoutImportDraft> drafts,
        WorkoutImportContext context,
        CancellationToken ct = default);
}
