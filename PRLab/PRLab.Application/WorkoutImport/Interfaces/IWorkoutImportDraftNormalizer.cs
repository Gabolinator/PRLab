using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportDraftNormalizer
{
    IReadOnlyList<WorkoutImportDraft> Normalize(
        IReadOnlyList<WorkoutImportDraft> drafts,
        WorkoutImportContext context);
}
