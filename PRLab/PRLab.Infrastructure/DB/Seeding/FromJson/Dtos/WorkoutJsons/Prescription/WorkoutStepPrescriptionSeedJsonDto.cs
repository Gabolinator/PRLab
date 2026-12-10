using PRLab.Application.Models.DB.Seeding.Catalog;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Exercise;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkoutStepPrescriptionSeedJsonDto
{
    public WorkTargetSeedJsonDto? WorkTarget { get; init; }

    public LoadTargetSeedJsonDto? LoadTarget { get; init; }

    public RestTargetSeedJsonDto? RestAfterStep { get; init; }

    public TimeConstraintSeedJsonDto? TimeConstraint { get; init; }

    public EstimatedDurationSeedJsonDto? EstimatedStepDuration { get; init; }

    public WorkIntentPrescriptionSeedJsonDto? IntentOverride { get; init; }

    public WorkPartitionPrescriptionSeedJsonDto? Partition { get; init; }

    public LateralityExecution? SideExecution { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<EquipmentConfigurationSeedJsonDto>? EquipmentConfigurationOverrides { get; init; }

    public IReadOnlyList<WorkoutExecutionOverrideSeedJsonDto>? ExecutionOverrides { get; init; }

    public IReadOnlyList<WorkoutAssistanceOverrideSeedJsonDto>? AssistanceOverrides { get; init; }

    public static WorkoutStepPrescriptionSeedJsonDto? FromPrescription(
        WorkoutStepPrescription? prescription,
        ExerciseEntity? exercise = null,
        EquipmentSeedCatalog? equipment = null)
    {
        if (prescription is null)
        {
            return null;
        }

        return new WorkoutStepPrescriptionSeedJsonDto
        {
            WorkTarget = WorkTargetSeedJsonDto.FromWorkTarget(prescription.WorkTarget),
            LoadTarget = LoadTargetSeedJsonDto.FromLoadTarget(prescription.LoadTarget),
            RestAfterStep = RestTargetSeedJsonDto.FromRestTarget(prescription.RestAfterStep),
            TimeConstraint = TimeConstraintSeedJsonDto.FromTimeConstraint(
                prescription.TimeConstraint),
            EstimatedStepDuration = EstimatedDurationSeedJsonDto.FromEstimatedDuration(
                prescription.EstimatedStepDuration),
            IntentOverride = WorkIntentPrescriptionSeedJsonDto.FromNullableWorkIntentPrescription(
                prescription.IntentOverride),
            Partition = WorkPartitionPrescriptionSeedJsonDto.FromPartition(
                prescription.Partition),
            SideExecution = prescription.SideExecution,
            EquipmentConfigurationOverrides = prescription.EquipmentConfigurationOverrides
                .Select(item => EquipmentConfigurationSeedJsonDto.FromConfiguration(item.Configuration, equipment) with
                {
                    ExerciseStepSequence = item.ExerciseStepId is { } id
                        ? exercise?.Steps.SingleOrDefault(step => step.Id == id)?.Sequence
                            ?? throw new InvalidOperationException($"Cannot export equipment override for missing exercise step '{id}'.")
                        : null
                }).ToArray(),
            ExecutionOverrides = prescription.ExecutionOverrides.Count == 0
                ? null
                : prescription.ExecutionOverrides.Select(item => new WorkoutExecutionOverrideSeedJsonDto(
                    exercise?.Steps.SingleOrDefault(step => step.Id == item.ExerciseStepId)?.Sequence
                        ?? throw new InvalidOperationException($"Cannot export execution override for missing exercise step '{item.ExerciseStepId}'."),
                    RepExecutionDetailsSeedJsonDto.FromRepExecutionDetails(item.ExecutionDetails))).ToArray(),
            AssistanceOverrides = prescription.AssistanceOverrides.Count == 0
                ? null
                : prescription.AssistanceOverrides.Select(item => new WorkoutAssistanceOverrideSeedJsonDto(
                    exercise?.Steps.SingleOrDefault(step => step.Id == item.ExerciseStepId)?.Sequence
                        ?? throw new InvalidOperationException($"Cannot export assistance override for missing exercise step '{item.ExerciseStepId}'."),
                    item.Configurations.Select(configuration => AssistanceConfigurationSeedJsonDto.FromDomain(configuration, equipment)).ToArray()))
                    .ToArray(),
            Notes = prescription.Notes
        };
    }
}

public sealed record WorkoutExecutionOverrideSeedJsonDto(
    int ExerciseStepSequence,
    RepExecutionDetailsSeedJsonDto ExecutionDetails);

public sealed record WorkoutAssistanceOverrideSeedJsonDto(
    int ExerciseStepSequence,
    IReadOnlyList<AssistanceConfigurationSeedJsonDto> Configurations);
