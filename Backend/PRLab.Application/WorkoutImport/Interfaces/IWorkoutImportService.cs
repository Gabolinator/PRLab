using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Result;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportService
{
    /// <exception cref="WorkoutImportExtractionException">The source could not be extracted.</exception>
    /// <exception cref="WorkoutImportInterpretationException">The source or profile could not be interpreted.</exception>
    Task<WorkoutImportResult> ExtractAndInterpretAsync(
        string filePath,
        string? profile,
        CancellationToken ct = default);

    /// <exception cref="WorkoutImportInterpretationException">The extracted source could not be interpreted.</exception>
    Task<WorkoutImportResult> InterpretAsync(
        IExtractedWorkoutSource extractedSource,
        WorkoutImportContext context,
        CancellationToken ct = default);

    Task<WorkoutImportResult> ExtractAndInterpretAsync(
        string filePath,
        WorkoutImportContext context,
        CancellationToken ct = default);

    Task<WorkoutImportResult> ExtractAndInterpretAsync(
        WorkoutImportSource source, WorkoutImportContext context, CancellationToken ct = default);
}
