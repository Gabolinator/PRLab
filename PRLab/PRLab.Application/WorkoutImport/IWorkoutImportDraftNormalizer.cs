using PRLab.Application.Models.ImportDraft;
using PRLab.Application.WorkoutImport.Model;

namespace PRLab.Application.WorkoutImport;

public interface IWorkoutImportDraftNormalizer
{
    IReadOnlyList<WorkoutImportDraft> Normalize(
        IReadOnlyList<WorkoutImportDraft> drafts,
        WorkoutImportContext context);
}
