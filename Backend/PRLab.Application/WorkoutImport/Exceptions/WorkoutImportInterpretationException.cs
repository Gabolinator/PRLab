namespace PRLab.Application.WorkoutImport.Exceptions;

public sealed class WorkoutImportInterpretationException : WorkoutImportException
{
    public WorkoutImportInterpretationException(string message)
        : base(message)
    {
    }

    public WorkoutImportInterpretationException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
