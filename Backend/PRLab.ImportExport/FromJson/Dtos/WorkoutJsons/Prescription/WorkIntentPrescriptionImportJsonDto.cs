using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkIntentPrescriptionImportJsonDto
{
    public WorkIntent WorkIntent { get; init; }

    public IReadOnlyList<MeasurementTargetImportJsonDto>? MeasurementTargets { get; init; }

    public static WorkIntentPrescriptionImportJsonDto FromWorkIntentPrescription(
        WorkIntentPrescription prescription)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        return new WorkIntentPrescriptionImportJsonDto
        {
            WorkIntent = prescription.WorkIntent,
            MeasurementTargets = prescription.MeasurementTargets.Select(target => MeasurementTargetImportJsonDto.FromTarget(target)!).ToArray()
        };
    }

    public static WorkIntentPrescriptionImportJsonDto? FromNullableWorkIntentPrescription(
        WorkIntentPrescription? prescription)
    {
        return prescription is null
            ? null
            : FromWorkIntentPrescription(prescription);
    }
}
