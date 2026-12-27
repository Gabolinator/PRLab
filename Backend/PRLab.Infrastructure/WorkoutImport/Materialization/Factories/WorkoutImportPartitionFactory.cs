using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

internal static class WorkoutImportPartitionFactory
{
    public static WorkPartitionPrescription CreateWorkPartition(
        WorkoutWorkPartitionImportDraft partition,
        RestTarget? rest,
        string sourceText) =>
        partition.Strategy switch
        {
            WorkPartitionStrategy.Repeated when partition.RepeatDetails.Count == 0 => WorkPartitionPrescription.Repeated(
                partition.RepeatCount ?? throw new ArgumentException("Repeated work requires a repeat count."),
                rest),
            WorkPartitionStrategy.SplitAnyhow when HasNoRepeatData(partition) => WorkPartitionPrescription.SplitAnyhow(rest),
            WorkPartitionStrategy.Unbroken when HasNoRepeatData(partition) && rest is null => WorkPartitionPrescription.Unbroken(),
            WorkPartitionStrategy.VariableRepeats when partition.RepeatCount is null ||
                partition.RepeatCount == partition.RepeatDetails.Count => WorkPartitionPrescription.VariableRepeats(
                partition.RepeatDetails.Select((repeat, index) => WorkRepeatPrescription.New(
                    index + 1,
                    workTarget: WorkoutImportTargetFactory.CreateWorkTarget(repeat.Work),
                    loadTarget: WorkoutImportTargetFactory.CreateLoadTarget(repeat.Load),
                    measurementOverrides: repeat.MeasurementTargets.Select(target => PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementOverride.Replace(target)).ToArray(),
                    restAfterRepeat: repeat.RestAfterRepeat is null ? null : WorkoutImportTargetFactory.CreateRestTarget(repeat.RestAfterRepeat, sourceText),
                    notes: repeat.Notes)).ToArray(),
                rest),
            _ => throw new ArgumentException($"Invalid repeat data for partition strategy '{partition.Strategy}'.")
        };

    private static bool HasNoRepeatData(WorkoutWorkPartitionImportDraft partition) =>
        partition.RepeatCount is null && partition.RepeatDetails.Count == 0;
}
