using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportInterpreter
{
    bool CanHandle(IExtractedWorkoutSource source);

    Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        IExtractedWorkoutSource source,
        WorkoutImportContext context,
        CancellationToken ct = default);
}

public interface IWorkoutImportInterpreter<in TExtractedSource>
    where TExtractedSource : IExtractedWorkoutSource
{
    Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        TExtractedSource source,
        WorkoutImportContext context,
        CancellationToken ct = default);
}
