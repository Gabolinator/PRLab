using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record BlockRepeatPrescriptionImportJsonDto
{
    public int RepeatCount { get; init; }

    public TimeSpan? PrepareTime { get; init; }

    public RestTargetImportJsonDto? RestBetweenRepeats { get; init; }

    public RestTargetImportJsonDto? RestAfterBlock { get; init; }

    public EstimatedDurationImportJsonDto? EstimatedRepeatDuration { get; init; }

    public static BlockRepeatPrescriptionImportJsonDto FromBlockRepeatPrescription(
        BlockRepeatPrescription prescription)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        return new BlockRepeatPrescriptionImportJsonDto
        {
            RepeatCount = prescription.RepeatCount,
            PrepareTime = prescription.PrepareTime,
            RestBetweenRepeats = RestTargetImportJsonDto.FromRestTarget(
                prescription.RestBetweenRepeats),
            RestAfterBlock = RestTargetImportJsonDto.FromRestTarget(
                prescription.RestAfterBlock),
            EstimatedRepeatDuration = EstimatedDurationImportJsonDto.FromEstimatedDuration(
                prescription.EstimatedRepeatDuration)
        };
    }
}