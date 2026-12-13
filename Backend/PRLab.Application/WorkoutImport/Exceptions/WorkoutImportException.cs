namespace PRLab.Application.WorkoutImport.Exceptions;

public class WorkoutImportException : Exception
{
    public WorkoutImportException(string message)
        : base(message)
    {
    }

    public WorkoutImportException(
        string message,
        Exception? innerException)
        : base(message, innerException)
    {
    }
}
