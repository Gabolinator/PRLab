using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportInterpreterCoordinator
{
    Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        IExtractedWorkoutSource source,
        WorkoutImportContext context,
        CancellationToken ct = default);
}