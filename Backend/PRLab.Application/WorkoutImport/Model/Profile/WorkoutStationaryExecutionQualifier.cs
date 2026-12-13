using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed record WorkoutStationaryExecutionQualifier(
    RepPositionExecutionIntent Intent,
    string? Position = null,
    int? DurationSeconds = null)
{
    public const string DefaultPosition = "Default";

    public static bool SelectsDefaultPosition(string? selector) =>
        string.Equals(selector?.Trim(), DefaultPosition, StringComparison.OrdinalIgnoreCase);
}
