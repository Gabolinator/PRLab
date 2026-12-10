using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Exceptions;

public sealed class WorkoutImportMaterializationException : WorkoutImportException
{
    public WorkoutImportMaterializationIssueCode Code { get; }

    private WorkoutImportMaterializationException(
        WorkoutImportMaterializationIssueCode code,
        string message,
        Exception? innerException)
        : base(message, innerException)
    {
        Code = code;
    }

    public static WorkoutImportMaterializationException InvalidDraft(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.InvalidDraft, message, innerException);

    public static WorkoutImportMaterializationException ExerciseNotFound(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.ExerciseNotFound, message, innerException);

    public static WorkoutImportMaterializationException MovementNotFound(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.MovementNotFound, message, innerException);

    public static WorkoutImportMaterializationException EquipmentNotFound(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.EquipmentNotFound, message, innerException);

    public static WorkoutImportMaterializationException InvalidPrescription(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.InvalidPrescription, message, innerException);

    public static WorkoutImportMaterializationException InvalidBlock(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.InvalidBlock, message, innerException);

    public static WorkoutImportMaterializationException InvalidSegment(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.InvalidSegment, message, innerException);

    public static WorkoutImportMaterializationException InvalidStep(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.InvalidStep, message, innerException);

    public static WorkoutImportMaterializationException UnresolvedLoadReference(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.UnresolvedLoadReference, message, innerException);

    public static WorkoutImportMaterializationException InaccessibleReference(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.InaccessibleReference, message, innerException);

    public static WorkoutImportMaterializationException NotImplemented(
        string message,
        Exception? innerException = null) =>
        new(WorkoutImportMaterializationIssueCode.NotImplemented, message, innerException);
}
