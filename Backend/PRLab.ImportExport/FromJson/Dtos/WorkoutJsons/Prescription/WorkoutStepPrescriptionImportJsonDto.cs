using PRLab.Application.Models.DB.Seeding.Catalog;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkoutStepPrescriptionImportJsonDto
{
    public WorkTargetImportJsonDto? WorkTarget { get; init; }
    public IReadOnlyList<MeasurementOverrideImportJsonDto>? MeasurementOverrides { get; init; }

    public LoadTargetImportJsonDto? LoadTarget { get; init; }

    public RestTargetImportJsonDto? RestAfterStep { get; init; }

    public TimeConstraintImportJsonDto? TimeConstraint { get; init; }

    public EstimatedDurationImportJsonDto? EstimatedStepDuration { get; init; }

    public WorkIntentPrescriptionImportJsonDto? IntentOverride { get; init; }

    public WorkPartitionPrescriptionImportJsonDto? Partition { get; init; }

    public LateralityExecution? SideExecution { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<EquipmentConfigurationImportJsonDto>? EquipmentConfigurationOverrides { get; init; }

    public IReadOnlyList<WorkoutExecutionOverrideImportJsonDto>? ExecutionOverrides { get; init; }

    public IReadOnlyList<WorkoutAssistanceOverrideImportJsonDto>? AssistanceOverrides { get; init; }

    public static WorkoutStepPrescriptionImportJsonDto? FromPrescription(
        WorkoutStepPrescription? prescription,
        ExerciseEntity? exercise = null,
        EquipmentSeedCatalog? equipment = null)
    {
        if (prescription is null)
        {
            return null;
        }

        return new WorkoutStepPrescriptionImportJsonDto
        {
            WorkTarget = WorkTargetImportJsonDto.FromWorkTarget(prescription.WorkTarget),
            MeasurementOverrides = prescription.MeasurementOverrides.Select(item => MeasurementOverrideImportJsonDto.FromDomain(item, exercise)).ToArray(),
            LoadTarget = LoadTargetImportJsonDto.FromLoadTarget(prescription.LoadTarget),
            RestAfterStep = RestTargetImportJsonDto.FromRestTarget(prescription.RestAfterStep),
            TimeConstraint = TimeConstraintImportJsonDto.FromTimeConstraint(
                prescription.TimeConstraint),
            EstimatedStepDuration = EstimatedDurationImportJsonDto.FromEstimatedDuration(
                prescription.EstimatedStepDuration),
            IntentOverride = WorkIntentPrescriptionImportJsonDto.FromNullableWorkIntentPrescription(
                prescription.IntentOverride),
            Partition = WorkPartitionPrescriptionImportJsonDto.FromPartition(
                prescription.Partition, exercise),
            SideExecution = prescription.SideExecution,
            EquipmentConfigurationOverrides = prescription.EquipmentConfigurationOverrides
                .Select(item => EquipmentConfigurationImportJsonDto.FromConfiguration(item.Configuration, equipment) with
                {
                    ExerciseStepSequence = item.ExerciseStepId is { } id
                        ? exercise?.Steps.SingleOrDefault(step => step.Id == id)?.Sequence
                            ?? throw new InvalidOperationException($"Cannot export equipment override for missing exercise step '{id}'.")
                        : null
                }).ToArray(),
            ExecutionOverrides = prescription.ExecutionOverrides.Count == 0
                ? null
                : prescription.ExecutionOverrides.Select(item => new WorkoutExecutionOverrideImportJsonDto(
                    exercise?.Steps.SingleOrDefault(step => step.Id == item.ExerciseStepId)?.Sequence
                        ?? throw new InvalidOperationException($"Cannot export execution override for missing exercise step '{item.ExerciseStepId}'."),
                    RepExecutionDetailsImportJsonDto.FromRepExecutionDetails(item.ExecutionDetails,
                        exercise?.Steps.SingleOrDefault(step => step.Id == item.ExerciseStepId)?.Movement))).ToArray(),
            AssistanceOverrides = prescription.AssistanceOverrides.Count == 0
                ? null
                : prescription.AssistanceOverrides.Select(item => new WorkoutAssistanceOverrideImportJsonDto(
                    exercise?.Steps.SingleOrDefault(step => step.Id == item.ExerciseStepId)?.Sequence
                        ?? throw new InvalidOperationException($"Cannot export assistance override for missing exercise step '{item.ExerciseStepId}'."),
                    item.Configurations.Select(configuration => AssistanceConfigurationImportJsonDto.FromDomain(configuration, equipment)).ToArray()))
                    .ToArray(),
            Notes = prescription.Notes
        };
    }
}

public sealed record WorkoutExecutionOverrideImportJsonDto(
    int ExerciseStepSequence,
    RepExecutionDetailsImportJsonDto ExecutionDetails);

public sealed record WorkoutAssistanceOverrideImportJsonDto(
    int ExerciseStepSequence,
    IReadOnlyList<AssistanceConfigurationImportJsonDto> Configurations);
