using PRLab.Application.Models.ImportDraft;
using PRLab.Application.WorkoutImport.Model;

namespace PRLab.Application.WorkoutImport;

public interface IWorkoutImportDraftValidator
{
    Task<WorkoutImportValidationResult> ValidateAsync(
        IReadOnlyList<WorkoutImportDraft> drafts,
        WorkoutImportContext context,
        CancellationToken ct = default);
}
