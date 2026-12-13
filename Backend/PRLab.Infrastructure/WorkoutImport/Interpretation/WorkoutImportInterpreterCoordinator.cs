using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Infrastructure.WorkoutImport.Interpretation;

public sealed class WorkoutImportInterpreterCoordinator(
    IEnumerable<IWorkoutImportInterpreter> interpreters)
    : IWorkoutImportInterpreterCoordinator
{
    public async Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        IExtractedWorkoutSource source,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var matchingInterpreters =
            interpreters
                .Where(interpreter => interpreter.CanHandle(source))
                .ToList();

        if (matchingInterpreters.Count == 0)
        {
            throw new WorkoutImportInterpretationException(
                $"No workout import interpreter supports " +
                $"'{source.GetType().Name}'.");
        }

        if (matchingInterpreters.Count > 1)
        {
            var interpreterNames = string.Join(
                ", ",
                matchingInterpreters.Select(
                    interpreter => interpreter.GetType().Name));

            throw new InvalidOperationException(
                $"Multiple workout import interpreters support " +
                $"'{source.GetType().Name}': {interpreterNames}.");
        }

        // todo , validate maybe using the llm model (tbd)
        return await matchingInterpreters[0].InterpretAsync(
            source,
            context,
            ct);
    }
}
