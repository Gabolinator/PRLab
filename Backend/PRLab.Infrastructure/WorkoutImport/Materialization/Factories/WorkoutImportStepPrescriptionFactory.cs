using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

internal static class WorkoutImportStepPrescriptionFactory
{
    public static WorkoutStepPrescription CreateWorkoutStepPrescriptionFromDraft(
        WorkoutStepImportDraft draftStep,
        WorkIntent segmentIntent,
        IReadOnlyList<EquipmentConfigurationOverride> equipment,
        IReadOnlyList<RepExecutionOverride> execution,
        IReadOnlyList<WorkoutAssistanceOverride> assistance)
    {
        try
        {
            var partition = draftStep.Partition;
            var partitionRest = partition?.RestBetweenRepeats;
            var rest = partitionRest is null ? null : WorkoutImportTargetFactory.CreateRestTarget(partitionRest, draftStep.SourceText);
            return WorkoutStepPrescription.New(
                workTarget: WorkoutImportTargetFactory.CreateWorkTarget(draftStep.Work),
                loadTarget: WorkoutImportTargetFactory.CreateExerciseLoadTarget(draftStep),
                restAfterStep: draftStep.Rest is null ? null : WorkoutImportTargetFactory.CreateRestTarget(draftStep.Rest, draftStep.SourceText),
                partition: partition is null ? null : WorkoutImportPartitionFactory.CreateWorkPartition(partition, rest, draftStep.SourceText),
                intentOverride: draftStep.Rate is { } rate
                    ? WorkIntentPrescription.New(segmentIntent, WorkoutImportTargetFactory.CreateRateIntensity(rate))
                    : null,
                equipmentConfigurationOverrides: equipment,
                executionOverrides: execution,
                assistanceOverrides: assistance);
        }
        catch (ArgumentException exception)
        {
            throw WorkoutImportMaterializationException.InvalidPrescription(
                $"Step '{draftStep.SourceText}' has an invalid prescription: {exception.Message}",
                exception);
        }
    }
}
