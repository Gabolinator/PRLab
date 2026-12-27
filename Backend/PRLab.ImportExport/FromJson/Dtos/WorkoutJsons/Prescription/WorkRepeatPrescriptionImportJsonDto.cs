using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkRepeatPrescriptionImportJsonDto
{
    public int Sequence { get; init; }

    public WorkTargetImportJsonDto? WorkTarget { get; init; }

    public LoadTargetImportJsonDto? LoadTarget { get; init; }

    public IReadOnlyList<MeasurementOverrideImportJsonDto>? MeasurementOverrides { get; init; }

    public RestTargetImportJsonDto? RestAfterRepeat { get; init; }

    public string? Notes { get; init; }

    public static WorkRepeatPrescriptionImportJsonDto FromRepeat(
        WorkRepeatPrescription repeat, PRLab.Domain.Model.Entity.Exercise? exercise = null)
    {
        ArgumentNullException.ThrowIfNull(repeat);

        return new WorkRepeatPrescriptionImportJsonDto
        {
            Sequence = repeat.Sequence,
            WorkTarget = WorkTargetImportJsonDto.FromWorkTarget(repeat.WorkTarget),
            LoadTarget = LoadTargetImportJsonDto.FromLoadTarget(repeat.LoadTarget),
            MeasurementOverrides = repeat.MeasurementOverrides.Select(item => MeasurementOverrideImportJsonDto.FromDomain(item, exercise)).ToArray(),
            RestAfterRepeat = RestTargetImportJsonDto.FromRestTarget(repeat.RestAfterRepeat),
            Notes = repeat.Notes
        };
    }
}
