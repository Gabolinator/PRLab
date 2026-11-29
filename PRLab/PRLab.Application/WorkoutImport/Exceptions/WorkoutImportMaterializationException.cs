using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Exceptions;

public sealed class WorkoutImportMaterializationException : WorkoutImportException
{
    public WorkoutImportMaterializationIssueCode Code { get; }

    public WorkoutImportMaterializationException(
        WorkoutImportMaterializationIssueCode code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public WorkoutImportMaterializationException(
        WorkoutImportMaterializationIssueCode code,
        string message,
        Exception innerException)
        : base(message, innerException)
    {
        Code = code;
    }
}
