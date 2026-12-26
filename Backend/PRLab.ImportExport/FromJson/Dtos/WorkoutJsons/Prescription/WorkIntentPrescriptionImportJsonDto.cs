using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkIntentPrescriptionImportJsonDto
{
    public WorkIntent WorkIntent { get; init; }

    public TargetIntensityImportJsonDto? TargetIntensity { get; init; }

    public static WorkIntentPrescriptionImportJsonDto FromWorkIntentPrescription(
        WorkIntentPrescription prescription)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        return new WorkIntentPrescriptionImportJsonDto
        {
            WorkIntent = prescription.WorkIntent,
            TargetIntensity = TargetIntensityImportJsonDto.FromTargetIntensity(
                prescription.TargetIntensity)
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