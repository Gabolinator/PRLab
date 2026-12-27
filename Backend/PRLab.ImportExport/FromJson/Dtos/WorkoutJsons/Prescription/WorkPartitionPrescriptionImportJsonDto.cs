using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkPartitionPrescriptionImportJsonDto
{
    public WorkPartitionStrategy Strategy { get; init; }

    public int? RepeatCount { get; init; }

    public RestTargetImportJsonDto? RestBetweenRepeats { get; init; }

    public IReadOnlyList<WorkRepeatPrescriptionImportJsonDto> RepeatDetails { get; init; } = [];

    public static WorkPartitionPrescriptionImportJsonDto? FromPartition(
        WorkPartitionPrescription? partition, PRLab.Domain.Model.Entity.Exercise? exercise = null)
    {
        if (partition is null)
        {
            return null;
        }

        return new WorkPartitionPrescriptionImportJsonDto
        {
            Strategy = partition.Strategy,
            RepeatCount = partition.RepeatCount,
            RestBetweenRepeats = RestTargetImportJsonDto.FromRestTarget(
                partition.RestBetweenRepeats),
            RepeatDetails = partition.RepeatDetails
                .OrderBy(repeat => repeat.Sequence)
                .Select(repeat => WorkRepeatPrescriptionImportJsonDto.FromRepeat(repeat, exercise))
                .ToList()
        };
    }
}
