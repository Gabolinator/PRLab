namespace PRLab.Application.WorkoutImport.Exceptions;

public sealed class WorkoutImportExtractionException : WorkoutImportException
{
    public WorkoutImportExtractionException(string message)
        : base(message)
    {
    }

    public WorkoutImportExtractionException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
