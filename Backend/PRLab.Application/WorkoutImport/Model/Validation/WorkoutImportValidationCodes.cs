namespace PRLab.Application.WorkoutImport.Model.Validation;

public static class WorkoutImportValidationCodes
{
    public const string InvalidIntervalScheduling = nameof(InvalidIntervalScheduling);
    public const string UnsupportedIntervalScheduling = nameof(UnsupportedIntervalScheduling);
    public const string MissingExercise = nameof(MissingExercise);
    public const string UnknownExercise = nameof(UnknownExercise);
    public const string MissingWorkTarget = nameof(MissingWorkTarget);
    public const string UnsupportedWorkTarget = nameof(UnsupportedWorkTarget);
    public const string UnsupportedExternalLoad = nameof(UnsupportedExternalLoad);
    public const string UnknownEquipment = nameof(UnknownEquipment);
    public const string InvalidEquipmentQuantity = nameof(InvalidEquipmentQuantity);
    public const string UnsupportedEquipmentConfiguration = nameof(UnsupportedEquipmentConfiguration);
    public const string DuplicateEquipment = nameof(DuplicateEquipment);
    public const string ConflictingEquipment = nameof(ConflictingEquipment);
    public const string ConflictingLoad = nameof(ConflictingLoad);
    public const string InvalidLoad = nameof(InvalidLoad);
    public const string InvalidWorkValue = nameof(InvalidWorkValue);
    public const string MissingRequiredData = nameof(MissingRequiredData);
}
