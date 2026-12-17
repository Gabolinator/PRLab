using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.API.Mapper.Shared;
using PRLab.Domain.Model.Value.Access;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
[UseStaticMapper(typeof(EquipmentConfigurationMapper))]
[UseStaticMapper(typeof(MovementMapper))]
public static partial class ExerciseMapper
{
    public static ExerciseGetDTO ToGetDTO(Exercise exercise)
    {
        return ToGetDTO(
            exercise,
            (LocalizationHelper.Language?)null
        );
    }

    public static ExerciseGetDTO ToGetDTO(
        Exercise exercise,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        var aliases =
            exercise.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray();

        var blocks =
            exercise.Steps
                .OrderBy(step => step.Sequence)
                .Select(ToStepGetDTO)
                .ToList();

        return MapResponse(
            exercise,
            DescriptionMapper.ToGetDTO(exercise.Description, language),
            blocks,
            aliases);
    }

    public static IReadOnlyCollection<ExerciseGetDTO> ToGetDTOs(
        IReadOnlyCollection<Exercise> exercises)
    {
        return ToGetDTOs(
            exercises,
            (LocalizationHelper.Language?)null
        );
    }

    public static IReadOnlyCollection<ExerciseGetDTO> ToGetDTOs(
        IReadOnlyCollection<Exercise> exercises,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(exercises);

        return exercises
            .Select(exercise => ToGetDTO(exercise, language))
            .ToList();
    }

    public static ExerciseSummaryDTO ToSummaryDTO(Exercise exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        return MapSummary(exercise);
    }

    public static Exercise ToEntity(
        ExercisePostDTO payload,
        User createdBy, Func<MovementId, Movement?>? resolveMovement = null)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(createdBy);

        var description = payload.Descriptor is null
            ? Description.New(null)
            : DescriptionMapper.ToEntity(payload.Descriptor);

        var exercise = Exercise.NewUserCreated(
            payload.Name,
            description,
            createdBy,
            payload.Visibility
        );

        foreach (var Step in payload.Steps.OrderBy(Step => Step.Sequence))
        {
            exercise.AddStep(
                movementId: IdentifierMapper.ToMovementId(Step.MovementId),
                value: Step.Target.Value,
                targetType: Step.Target.TargetType,
                loadTarget: ToLoadTarget(Step.LoadTarget),
                restBetweenReps: ToRestTarget(Step.RestBetweenReps),
                transitionAfterStep: ToRestTarget(Step.TransitionAfterStep),
                executionDetails: ToRepExecutionDetails(Step.ExecutionDetails),
                movement: Step.ExecutionDetails?.PositionExecutions.Count > 0 ? resolveMovement?.Invoke(IdentifierMapper.ToMovementId(Step.MovementId)) : null,
                changedBy: createdBy,
                equipmentConfigurations: Step.EquipmentConfigurations?.Select(configuration => configuration.ToDomain()).ToArray(),
                assistanceConfigurations: Step.AssistanceConfigurations
            );
        }

        return exercise;
    }

    public static WorkTarget ToWorkTarget(WorkTargetPostDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return WorkTarget.New(
            payload.Value,
            payload.TargetType
        );
    }

    [UserMapping]
    public static WorkTarget ToWorkTarget(WorkTargetPutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return WorkTarget.New(
            payload.Value,
            payload.TargetType
        );
    }

    public static LoadTarget? ToLoadTarget(LoadTargetPostDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return ToLoadTarget(
            payload.Value,
            payload.Type,
            payload.Unit
        );
    }

    [UserMapping]
    public static LoadTarget? ToLoadTarget(LoadTargetPutDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return ToLoadTarget(
            payload.Value,
            payload.Type,
            payload.Unit
        );
    }

    public static RestTarget? ToRestTarget(RestTargetPostDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return ToRestTarget(payload.Seconds);
    }

    [UserMapping]
    public static RestTarget? ToRestTarget(RestTargetPutDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return ToRestTarget(payload.Seconds);
    }

    [UserMapping]
    public static RepExecutionDetails? ToRepExecutionDetails(RepExecutionDetailsDTO? payload) =>
        payload is null ? null : RepExecutionDetails.New(
            ToPhase(payload.Eccentric),
            ToPhase(payload.Concentric),
            payload.PositionExecutions.Select(position =>
                RepPositionExecutionDetails.New(IdentifierMapper.ToMovementExecutionPositionId(position.PositionId), position.Intent, position.DurationSeconds)),
            payload.Intent);

    private static RepPhaseExecutionDetails? ToPhase(RepPhaseExecutionDetailsDTO? phase) =>
        phase is null ? null : RepPhaseExecutionDetails.New(phase.Intent, phase.DurationSeconds);

    private static LoadTarget ToLoadTarget(
        decimal? value,
        LoadTargetType type,
        LoadUnit? unit)
    {
        return type switch
        {
            LoadTargetType.None => LoadTarget.None(),

            LoadTargetType.BodyWeight => LoadTarget.BodyWeight(),

            LoadTargetType.ExternalLoad => LoadTarget.ExternalLoad(
                RequireLoadValue(value, type),
                RequireLoadUnit(unit, type)
            ),

            LoadTargetType.AddedBodyWeightLoad => LoadTarget.AddedBodyWeightLoad(
                RequireLoadValue(value, type),
                RequireLoadUnit(unit, type)
            ),

            LoadTargetType.AssistedBodyWeight => LoadTarget.AssistedBodyWeight(
                RequireLoadValue(value, type),
                RequireLoadUnit(unit, type)
            ),

            _ => throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Unsupported load target type.")
        };
    }

    private static RestTarget ToRestTarget(int? seconds)
    {
        if (seconds is null)
        {
            return RestTarget.None();
        }

        return RestTarget.SecondsDuration(seconds.Value);
    }

    private static decimal RequireLoadValue(
        decimal? value,
        LoadTargetType type)
    {
        if (!value.HasValue)
        {
            throw new ArgumentException($"Load value is required for {type}.");
        }

        return value.Value;
    }

    private static LoadUnit RequireLoadUnit(
        LoadUnit? unit,
        LoadTargetType type)
    {
        if (!unit.HasValue)
        {
            throw new ArgumentException($"Load unit is required for {type}.");
        }

        return unit.Value;
    }

    [MapProperty(nameof(Exercise.Visibility) + "." + nameof(VisibilityInfo.Scope), nameof(ExerciseGetDTO.Visibility))]
    private static partial ExerciseGetDTO MapResponse(
        Exercise exercise,
        DescriptionGetDTO description,
        IReadOnlyList<ExerciseStepGetDTO> blocks,
        IReadOnlyList<string> aliases);

    private static partial ExerciseSummaryDTO MapSummary(Exercise exercise);

    [MapProperty(nameof(ExerciseSteps.TransitionAfterStep), nameof(ExerciseStepGetDTO.TransitionAfterBlock))]
    private static partial ExerciseStepGetDTO ToStepGetDTO(ExerciseSteps step);

    private static partial WorkTargetGetDTO MapWorkTarget(WorkTarget target);

    private static partial LoadTargetGetDTO MapLoadTarget(LoadTarget target);

    private static partial RestTargetGetDTO MapRestTarget(RestTarget target);

    private static partial RepExecutionDetailsDTO MapExecutionDetails(RepExecutionDetails details);
}
