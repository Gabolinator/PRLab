using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Application.WorkoutImport.Interpretation;

public abstract class WorkoutImportInterpreter<TExtractedSource>
    : IWorkoutImportInterpreter,
        IWorkoutImportInterpreter<TExtractedSource>
    where TExtractedSource : IExtractedWorkoutSource
{
    public bool CanHandle(IExtractedWorkoutSource source)
    {
        return source is TExtractedSource;
    }

    public async Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        IExtractedWorkoutSource source,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        if (source is not TExtractedSource typedSource)
        {
            throw new WorkoutImportInterpretationException(
                $"Expected source of type '{typeof(TExtractedSource).Name}', " +
                $"but received '{source.GetType().Name}'.");
        }

        return await InterpretAsync(
            typedSource,
            context,
            ct);
    }

    public abstract Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        TExtractedSource source,
        WorkoutImportContext context,
        CancellationToken ct = default);
}
