using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.Infrastructure.WorkoutImport.Extraction;

public class WorkoutImportExtractorCoordinator(
    IEnumerable<IWorkoutSourceExtractor> sourceExtractors,
    IAppLogger logger) : IWorkoutImportExtractorCoordinator
{
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);

    public async Task<IExtractedWorkoutSource> ExtractAsync(
        string? filePath,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ct.ThrowIfCancellationRequested();

        var content = await ReadSourceFileAsync(filePath, ct);
        if (content.Length == 0)
        {
            throw new WorkoutImportExtractionException($"Workout import file '{filePath}' is empty.");
        }

        var source = WorkoutImportSource.FromFile(
            Path.GetFileName(filePath),
            content,
            sourceReference: Path.GetFullPath(filePath));
        
        return await ExtractAsync(source, ct);
    }

    public async Task<IExtractedWorkoutSource> ExtractAsync(WorkoutImportSource source, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ct.ThrowIfCancellationRequested();
        var extractor = sourceExtractors
            .FirstOrDefault(sourceExtractor =>
                sourceExtractor.CanHandle(source));

        if (extractor is null)
        {
            throw new WorkoutImportExtractionException(
                $"No workout source extractor supports file '{source.FileName}'.");
        }

        logger.Log(
            nameof(WorkoutImportExtractorCoordinator),
            $"Using extractor: {extractor.GetType().Name}");
        
        return await extractor.ExtractAsync(source, ct);
    }

    private static async Task<byte[]> ReadSourceFileAsync(string filePath, CancellationToken ct)
    {
        try
        {
            return await File.ReadAllBytesAsync(filePath, ct);
        }
        catch (Exception exception) when (exception is FileNotFoundException
            or DirectoryNotFoundException or UnauthorizedAccessException or PathTooLongException
            || exception is IOException { HResult: SharingViolation or LockViolation })
        {
            throw new WorkoutImportExtractionException(
                $"Could not open workout import file '{filePath}': {exception.Message}",
                exception);
        }
    }
}
