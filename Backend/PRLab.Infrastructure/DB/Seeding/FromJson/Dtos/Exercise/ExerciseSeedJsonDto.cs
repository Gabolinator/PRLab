using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using LoadReferenceSeedJsonDto = PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription.LoadReferenceSeedJsonDto;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Exercise;

public sealed record ExerciseSeedJsonDto
{
    public Guid? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<string>? Aliases { get; init; }

    public string NameKey { get; init; } = string.Empty;

    public DescriptionSeedJsonDto? Description { get; init; }

    public IReadOnlyList<ExerciseStepsSeedJsonDto> Steps { get; init; } = [];

    public DataOrigin Origin { get; init; } = DataOrigin.BuiltIn;

    public Guid? OwnerUserId { get; init; }
    
    public VisibilityScope? VisibilityScope { get; init; }

    public SeedAction Action { get; init; } = SeedAction.Ignore;

    public static ExerciseSeedJsonDto FromExercise(Domain.Model.Entity.Exercise exercise, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        return new ExerciseSeedJsonDto
        {
            Id = exercise.Id.Value,
            Name = exercise.Name,
            Aliases = exercise.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray(),
            NameKey = exercise.NameKey,
            Description = exercise.Description is null
                ? null
                : DescriptionSeedJsonDto.FromDescription(exercise.Description),
            Steps = exercise.Steps
                .OrderBy(block => block.Sequence)
                .Select(step => ExerciseStepsSeedJsonDto.FromExerciseStep(step, equipment))
                .ToList(),
            Origin = exercise.Ownership.Origin,
            OwnerUserId = exercise.Ownership.OwnerUserId?.Value,
            Action = SeedAction.Ignore,
            VisibilityScope = exercise.Visibility.Scope
        };
    }
}

public sealed record ExerciseStepsSeedJsonDto
{
    public Guid? Id { get; init; }

    public int Sequence { get; init; }

    public SeedEntityReferenceJsonDto Movement { get; init; } = new();

    public WorkTargetSeedJsonDto Target { get; init; } = new();

    public LoadTargetSeedJsonDto? LoadTarget { get; init; }

    public RestTargetSeedJsonDto? RestBetweenReps { get; init; }

    public RestTargetSeedJsonDto? TransitionAfterStep { get; init; }

    public IReadOnlyList<EquipmentConfigurationSeedJsonDto>? EquipmentConfigurations { get; init; }

    public IReadOnlyList<AssistanceConfigurationSeedJsonDto>? AssistanceConfigurations { get; init; }

    public RepExecutionDetailsSeedJsonDto? ExecutionDetails { get; init; }

    public static ExerciseStepsSeedJsonDto FromExerciseStep(ExerciseSteps exerciseSteps, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(exerciseSteps);

        return new ExerciseStepsSeedJsonDto
        {
            Id = exerciseSteps.Id.Value,
            Sequence = exerciseSteps.Sequence,
            Movement = exerciseSteps.Movement is not null
                ? SeedEntityReferenceJsonDto.FromMovement(exerciseSteps.Movement)
                : new SeedEntityReferenceJsonDto
                {
                    Id = exerciseSteps.MovementId.Value,
                },
            Target = WorkTargetSeedJsonDto.FromWorkTarget(exerciseSteps.Target),
            LoadTarget = exerciseSteps.LoadTarget.Type == LoadTargetType.None
                ? null
                : LoadTargetSeedJsonDto.FromLoadTarget(exerciseSteps.LoadTarget),
            RestBetweenReps = exerciseSteps.RestBetweenReps.IsEmpty()
                ? null
                : RestTargetSeedJsonDto.FromRestTarget(exerciseSteps.RestBetweenReps),
            TransitionAfterStep = exerciseSteps.TransitionAfterStep.IsEmpty()
                ? null
                : RestTargetSeedJsonDto.FromRestTarget(exerciseSteps.TransitionAfterStep),
            EquipmentConfigurations = exerciseSteps.EquipmentConfigurations
                .Select(item => EquipmentConfigurationSeedJsonDto.FromConfiguration(item, equipment)).ToArray(),
            AssistanceConfigurations = exerciseSteps.AssistanceConfigurations
                .Select(item => AssistanceConfigurationSeedJsonDto.FromDomain(item, equipment)).ToArray(),
            ExecutionDetails = exerciseSteps.ExecutionDetails.IsEmpty()
                ? null
                : RepExecutionDetailsSeedJsonDto.FromRepExecutionDetails(exerciseSteps.ExecutionDetails),
        };
    }
}

public sealed record WorkTargetSeedJsonDto
{
    public decimal Value { get; init; }

    public WorkTargetType TargetType { get; init; }
    public WorkTargetScope Scope { get; init; }

    public static WorkTargetSeedJsonDto FromWorkTarget(WorkTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return new WorkTargetSeedJsonDto
        {
            Value = target.Value,
            TargetType = target.TargetType,
            Scope = target.Scope,
        };
    }
}

public sealed record LoadTargetSeedJsonDto
{
    public decimal? Value { get; init; }

    public LoadTargetType Type { get; init; }

    public LoadUnit? Unit { get; init; }
    public int? ReferenceRepMax { get; init; }
    public LoadReferenceSeedJsonDto? LoadReference { get; init; }

    public static LoadTargetSeedJsonDto FromLoadTarget(LoadTarget loadTarget)
    {
        ArgumentNullException.ThrowIfNull(loadTarget);

        return new LoadTargetSeedJsonDto
        {
            Value = loadTarget.Value,
            Type = loadTarget.Type,
            Unit = loadTarget.Unit,
            ReferenceRepMax = loadTarget.ReferenceRepMax,
            LoadReference = LoadReferenceSeedJsonDto.FromLoadReference(loadTarget.LoadReference),
        };
    }
}

public sealed record RestTargetSeedJsonDto
{
    public int? Seconds { get; init; }
    public RestPolicy? Policy { get; init; }
    public int? MinimumSeconds { get; init; }
    public int? MaximumSeconds { get; init; }

    public static RestTargetSeedJsonDto FromRestTarget(RestTarget restTarget)
    {
        ArgumentNullException.ThrowIfNull(restTarget);

        return new RestTargetSeedJsonDto
        {
            Seconds = restTarget.Seconds,
            Policy = restTarget.Policy,
            MinimumSeconds = restTarget.MinimumSeconds,
            MaximumSeconds = restTarget.MaximumSeconds,
        };
    }
}

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record RepExecutionDetailsSeedJsonDto
{
    public RepPhaseExecutionSeedJsonDto? Eccentric { get; init; }
    public RepPhaseExecutionSeedJsonDto? Concentric { get; init; }
    public IReadOnlyList<RepPositionExecutionSeedJsonDto> PositionExecutions { get; init; } = [];
    public string? Intent { get; init; }

    public RepExecutionDetails ToDomain() =>
        RepExecutionDetails.New(
            Eccentric?.ToDomain(),
            Concentric?.ToDomain(),
            PositionExecutions.Select(position => RepPositionExecutionDetails.New(
                MovementExecutionPositionId.FromGuid(position.PositionId), position.Intent, position.DurationSeconds)),
            Intent);

    public static RepExecutionDetailsSeedJsonDto FromRepExecutionDetails(RepExecutionDetails details) =>
        new()
        {
            Eccentric = RepPhaseExecutionSeedJsonDto.FromDomain(details.Eccentric),
            Concentric = RepPhaseExecutionSeedJsonDto.FromDomain(details.Concentric),
            PositionExecutions = details.PositionExecutions
                .Select(position => new RepPositionExecutionSeedJsonDto(position.PositionId.Value, position.Intent, position.DurationSeconds))
                .ToArray(),
            Intent = details.Intent
        };
}

public sealed record RepPhaseExecutionSeedJsonDto(RepPhaseExecutionIntent? Intent, int? DurationSeconds)
{
    public RepPhaseExecutionDetails ToDomain() => RepPhaseExecutionDetails.New(Intent, DurationSeconds);

    public static RepPhaseExecutionSeedJsonDto? FromDomain(RepPhaseExecutionDetails? phase) =>
        phase is null ? null : new(phase.Intent, phase.DurationSeconds);
}

public sealed record RepPositionExecutionSeedJsonDto(Guid PositionId, RepPositionExecutionIntent Intent, int? DurationSeconds);
