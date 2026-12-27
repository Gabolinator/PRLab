using PRLab.Application.Models.Import;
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
using LoadReferenceImportJsonDto = PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription.LoadReferenceImportJsonDto;

namespace PRLab.ImportExport.FromJson.Dtos.Exercise;

public sealed record ExerciseImportJsonDto : EntityImportData
{

    public IReadOnlyList<string>? Aliases { get; init; }

    public DescriptionImportJsonDto? Description { get; init; }

    public IReadOnlyList<ExerciseStepsImportJsonDto> Steps { get; init; } = [];

    public static ExerciseImportJsonDto FromExercise(Domain.Model.Entity.Exercise exercise, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        return new ExerciseImportJsonDto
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
                : DescriptionImportJsonDto.FromDescription(exercise.Description),
            Steps = exercise.Steps
                .OrderBy(block => block.Sequence)
                .Select(step => ExerciseStepsImportJsonDto.FromExerciseStep(step, equipment))
                .ToList(),
            Origin = exercise.Ownership.Origin,
            OwnerUserId = exercise.Ownership.OwnerUserId?.Value,
            Action = ImportOperation.Ignore,
            VisibilityScope = exercise.Visibility.Scope
        };
    }
}

public sealed record ExerciseStepsImportJsonDto
{
    public Guid? Id { get; init; }

    public int Sequence { get; init; }

    public EntityReferenceJsonDto Movement { get; init; } = new();

    public WorkTargetImportJsonDto Target { get; init; } = new();

    private LateralityExecution? sideExecution;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.Never)]
    public LateralityExecution? SideExecution
    {
        get => sideExecution;
        init
        {
            sideExecution = value;
            WasSideExecutionProvided = true;
        }
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool WasSideExecutionProvided { get; private set; }

    public IReadOnlyList<PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription.MeasurementTargetImportJsonDto>? MeasurementTargets { get; init; }

    public LoadTargetImportJsonDto? LoadTarget { get; init; }

    public RestTargetImportJsonDto? RestBetweenReps { get; init; }

    public RestTargetImportJsonDto? TransitionAfterStep { get; init; }

    public IReadOnlyList<EquipmentConfigurationImportJsonDto>? EquipmentConfigurations { get; init; }

    public IReadOnlyList<AssistanceConfigurationImportJsonDto>? AssistanceConfigurations { get; init; }

    public RepExecutionDetailsImportJsonDto? ExecutionDetails { get; init; }

    public static ExerciseStepsImportJsonDto FromExerciseStep(ExerciseSteps exerciseSteps, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(exerciseSteps);

        return new ExerciseStepsImportJsonDto
        {
            Id = exerciseSteps.Id.Value,
            Sequence = exerciseSteps.Sequence,
            Movement = exerciseSteps.Movement is not null
                ? EntityReferenceJsonDto.FromMovement(exerciseSteps.Movement)
                : new EntityReferenceJsonDto
                {
                    Id = exerciseSteps.MovementId.Value,
                },
            Target = WorkTargetImportJsonDto.FromWorkTarget(exerciseSteps.Target),
            SideExecution = exerciseSteps.SideExecution,
            MeasurementTargets = exerciseSteps.MeasurementTargets.Select(target => PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription.MeasurementTargetImportJsonDto.FromTarget(target)!).ToArray(),
            LoadTarget = exerciseSteps.LoadTarget.Type == LoadTargetType.None
                ? null
                : LoadTargetImportJsonDto.FromLoadTarget(exerciseSteps.LoadTarget),
            RestBetweenReps = exerciseSteps.RestBetweenReps.IsEmpty()
                ? null
                : RestTargetImportJsonDto.FromRestTarget(exerciseSteps.RestBetweenReps),
            TransitionAfterStep = exerciseSteps.TransitionAfterStep.IsEmpty()
                ? null
                : RestTargetImportJsonDto.FromRestTarget(exerciseSteps.TransitionAfterStep),
            EquipmentConfigurations = exerciseSteps.EquipmentConfigurations
                .Select(item => EquipmentConfigurationImportJsonDto.FromConfiguration(item, equipment)).ToArray(),
            AssistanceConfigurations = exerciseSteps.AssistanceConfigurations
                .Select(item => AssistanceConfigurationImportJsonDto.FromDomain(item, equipment)).ToArray(),
            ExecutionDetails = exerciseSteps.ExecutionDetails.IsEmpty()
                ? null
                : RepExecutionDetailsImportJsonDto.FromRepExecutionDetails(exerciseSteps.ExecutionDetails, exerciseSteps.Movement),
        };
    }
}

public sealed record WorkTargetImportJsonDto
{
    public decimal Value { get; init; }

    public WorkTargetType TargetType { get; init; }
    public WorkTargetScope Scope { get; init; }

    public static WorkTargetImportJsonDto FromWorkTarget(WorkTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return new WorkTargetImportJsonDto
        {
            Value = target.Value,
            TargetType = target.TargetType,
            Scope = target.Scope,
        };
    }
}

public sealed record LoadTargetImportJsonDto
{
    public decimal? Value { get; init; }

    public LoadTargetType Type { get; init; }

    public LoadUnit? Unit { get; init; }
    public int? ReferenceRepMax { get; init; }
    public LoadReferenceImportJsonDto? LoadReference { get; init; }

    public static LoadTargetImportJsonDto FromLoadTarget(LoadTarget loadTarget)
    {
        ArgumentNullException.ThrowIfNull(loadTarget);

        return new LoadTargetImportJsonDto
        {
            Value = loadTarget.Value,
            Type = loadTarget.Type,
            Unit = loadTarget.Unit,
            ReferenceRepMax = loadTarget.ReferenceRepMax,
            LoadReference = LoadReferenceImportJsonDto.FromLoadReference(loadTarget.LoadReference),
        };
    }
}

public sealed record RestTargetImportJsonDto
{
    public int? Seconds { get; init; }
    public RestPolicy? Policy { get; init; }
    public int? MinimumSeconds { get; init; }
    public int? MaximumSeconds { get; init; }

    public static RestTargetImportJsonDto FromRestTarget(RestTarget restTarget)
    {
        ArgumentNullException.ThrowIfNull(restTarget);

        return new RestTargetImportJsonDto
        {
            Seconds = restTarget.Seconds,
            Policy = restTarget.Policy,
            MinimumSeconds = restTarget.MinimumSeconds,
            MaximumSeconds = restTarget.MaximumSeconds,
        };
    }
}

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record RepExecutionDetailsImportJsonDto
{
    public RepPhaseExecutionImportJsonDto? Eccentric { get; init; }
    public RepPhaseExecutionImportJsonDto? Concentric { get; init; }
    public IReadOnlyList<RepPositionExecutionImportJsonDto> PositionExecutions { get; init; } = [];
    public string? Intent { get; init; }

    public RepExecutionDetails ToDomain(PRLab.Domain.Model.Entity.Movement? movement = null, bool ignoreReferenceIds = false) =>
        RepExecutionDetails.New(
            Eccentric?.ToDomain(),
            Concentric?.ToDomain(),
            PositionExecutions.Select(position => RepPositionExecutionDetails.New(
                position.Resolve(movement, ignoreReferenceIds), position.Intent, position.DurationSeconds)),
            Intent);

    public static RepExecutionDetailsImportJsonDto FromRepExecutionDetails(RepExecutionDetails details, PRLab.Domain.Model.Entity.Movement? movement = null) =>
        new()
        {
            Eccentric = RepPhaseExecutionImportJsonDto.FromDomain(details.Eccentric),
            Concentric = RepPhaseExecutionImportJsonDto.FromDomain(details.Concentric),
            PositionExecutions = details.PositionExecutions
                .Select(position => new RepPositionExecutionImportJsonDto(position.PositionId.Value, position.Intent, position.DurationSeconds,
                    movement?.ExecutionPositions.SingleOrDefault(candidate => candidate.Id == position.PositionId)?.NameKey))
                .ToArray(),
            Intent = details.Intent
        };
}

public sealed record RepPhaseExecutionImportJsonDto(RepPhaseExecutionIntent? Intent, int? DurationSeconds)
{
    public RepPhaseExecutionDetails ToDomain() => RepPhaseExecutionDetails.New(Intent, DurationSeconds);

    public static RepPhaseExecutionImportJsonDto? FromDomain(RepPhaseExecutionDetails? phase) =>
        phase is null ? null : new(phase.Intent, phase.DurationSeconds);
}

public sealed record RepPositionExecutionImportJsonDto(Guid PositionId, RepPositionExecutionIntent Intent, int? DurationSeconds, string? PositionNameKey = null)
{
    public MovementExecutionPositionId Resolve(PRLab.Domain.Model.Entity.Movement? movement, bool ignoreReferenceIds)
    {
        var id = MovementExecutionPositionId.FromGuid(PositionId);
        if (movement is null) return id;
        var byId = movement.ExecutionPositions.SingleOrDefault(position => position.Id == id);
        var byName = PositionNameKey is null ? null : movement.ExecutionPositions.SingleOrDefault(position => position.NameKey == PositionNameKey);
        if (!ignoreReferenceIds && byId is not null)
        {
            if (PositionNameKey is not null && byName?.Id != byId.Id)
                throw new ArgumentException($"Execution position '{PositionId}' conflicts with '{PositionNameKey}' on movement '{movement.Name}'.");
            return byId.Id;
        }
        if (byName is not null) return byName.Id;
        if (PositionNameKey is null && byId is not null) return byId.Id;
        throw new ArgumentException($"Execution position '{PositionNameKey ?? PositionId.ToString()}' was not found on movement '{movement.Name}'.");
    }
}
