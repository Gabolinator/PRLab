using PRLab.API.DTO.Exercise;
using PRLab.API.DTO.Exercise.Relation;
using PRLab.API.DTO.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper;

public static class ExerciseMapper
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

        return new ExerciseGetDTO(
            exercise.Id,
            exercise.Name,
            DescriptionMapper.ToGetDTO(exercise.Description, language),
            exercise.Steps
                .OrderBy(Step => Step.Sequence)
                .Select(Step => ToStepGetDTO(Step, language))
                .ToList(),
            exercise.Visibility.Scope)
        {
            Aliases = aliases
        };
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

        return new ExerciseSummaryDTO(
            exercise.Id,
            exercise.Name
        );
    }

    public static Exercise ToEntity(
        ExercisePostDTO payload,
        User createdBy)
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
                movementId: Step.MovementId,
                value: Step.Target.Value,
                targetType: Step.Target.TargetType,
                loadTarget: ToLoadTarget(Step.LoadTarget),
                restBetweenReps: ToRestTarget(Step.RestBetweenReps),
                transitionAfterStep: ToRestTarget(Step.TransitionAfterStep),
                executionDetails: ToRepExecutionDetails(Step.ExecutionDetails),
                changedBy: createdBy,
                equipmentConfigurations: Step.EquipmentConfigurations?.Select(configuration => configuration.ToDomain()).ToArray()
            );
        }

        return exercise;
    }

    private static ExerciseStepGetDTO ToStepGetDTO(
        ExerciseSteps steps,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(steps);

        return new ExerciseStepGetDTO(
            steps.Id,
            steps.Sequence,
            new MovementSummaryDTO(
                steps.Movement.Id,
                steps.Movement.Name,
                steps.Movement.Technique
            ),
            ToWorkTargetGetDTO(steps.Target),
            ToLoadTargetGetDTO(steps.LoadTarget),
            ToRestTargetGetDTO(steps.RestBetweenReps),
            ToRestTargetGetDTO(steps.TransitionAfterStep),
            ToRepExecutionDetailsGetDTO(steps.ExecutionDetails),
            steps.EquipmentConfigurations.Select(EquipmentConfigurationDTO.FromDomain).ToArray()
        );
    }

    private static WorkTargetGetDTO ToWorkTargetGetDTO(WorkTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return new WorkTargetGetDTO(
            target.Value,
            target.TargetType
        );
    }

    private static LoadTargetGetDTO ToLoadTargetGetDTO(LoadTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return new LoadTargetGetDTO(
            target.Value,
            target.Type,
            target.Unit
        );
    }

    private static RestTargetGetDTO ToRestTargetGetDTO(RestTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return new RestTargetGetDTO(
            target.Seconds
        );
    }

    private static RepExecutionDetailsGetDTO ToRepExecutionDetailsGetDTO(
        RepExecutionDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);

        return new RepExecutionDetailsGetDTO(
            details.EccentricSeconds,
            details.BottomPauseSeconds,
            details.ConcentricSeconds,
            details.TopPauseSeconds,
            details.EccentricIntent,
            details.BottomIntent,
            details.ConcentricIntent,
            details.TopIntent,
            details.Intent
        );
    }

    public static WorkTarget ToWorkTarget(WorkTargetPostDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return WorkTarget.New(
            payload.Value,
            payload.TargetType
        );
    }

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

    public static RestTarget? ToRestTarget(RestTargetPutDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return ToRestTarget(payload.Seconds);
    }

    public static RepExecutionDetails? ToRepExecutionDetails(
        RepExecutionDetailsPostDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return RepExecutionDetails.New(
            payload.EccentricSeconds,
            payload.BottomPauseSeconds,
            payload.ConcentricSeconds,
            payload.TopPauseSeconds,
            payload.EccentricIntent,
            payload.BottomIntent,
            payload.ConcentricIntent,
            payload.TopIntent,
            payload.Intent
        );
    }

    public static RepExecutionDetails? ToRepExecutionDetails(
        RepExecutionDetailsPutDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return RepExecutionDetails.New(
            payload.EccentricSeconds,
            payload.BottomPauseSeconds,
            payload.ConcentricSeconds,
            payload.TopPauseSeconds,
            payload.EccentricIntent,
            payload.BottomIntent,
            payload.ConcentricIntent,
            payload.TopIntent,
            payload.Intent
        );
    }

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
}
