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
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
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

    [UserMapping]
    public static WorkTarget ToWorkTarget(WorkTargetPostDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return CreateWorkTarget(payload.Value, payload.TargetType, payload.Scope);
    }

    [UserMapping]
    public static WorkTarget ToWorkTarget(WorkTargetPutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return CreateWorkTarget(payload.Value, payload.TargetType, payload.Scope);
    }

    [UserMapping]
    public static LoadTarget? ToLoadTarget(LoadTargetPostDTO? payload) =>
        payload is null ? null : LoadTarget.New(payload.Value, payload.Type, payload.Unit,
            ToLoadReference(payload.LoadReference), payload.ReferenceRepMax);

    [UserMapping]
    public static LoadTarget? ToLoadTarget(LoadTargetPutDTO? payload) =>
        payload is null ? null : LoadTarget.New(payload.Value, payload.Type, payload.Unit,
            ToLoadReference(payload.LoadReference), payload.ReferenceRepMax);

    [UserMapping]
    public static RestTarget? ToRestTarget(RestTargetPostDTO? payload) =>
        payload is null ? null : ToRestTarget(payload.Policy, payload.Seconds, payload.MinimumSeconds, payload.MaximumSeconds);

    [UserMapping]
    public static RestTarget? ToRestTarget(RestTargetPutDTO? payload) =>
        payload is null ? null : ToRestTarget(payload.Policy, payload.Seconds, payload.MinimumSeconds, payload.MaximumSeconds);

    [UserMapping]
    public static RepExecutionDetails? ToRepExecutionDetails(RepExecutionDetailsDTO? payload)
    {
        if (payload is null)
        {
            return null;
        }

        return RepExecutionDetails.New(
            ToPhase(payload.Eccentric),
            ToPhase(payload.Concentric),
            (payload.PositionExecutions ?? []).Select(ToPositionExecution),
            payload.Intent);
    }

    [UserMapping]
    public static IReadOnlyCollection<EquipmentConfiguration>? MapEquipmentConfigurations(
        IReadOnlyList<EquipmentConfigurationDTO>? configurations) =>
        configurations?.Select(configuration =>
        {
            ArgumentNullException.ThrowIfNull(configuration);
            return configuration.ToDomain();
        }).ToArray();

    private static WorkTarget CreateWorkTarget(decimal value, WorkTargetType targetType, WorkTargetScope scope)
    {
        if (!Enum.IsDefined(targetType) || targetType == WorkTargetType.Unspecified)
        {
            throw new ArgumentException("A valid work target type is required.", nameof(targetType));
        }

        return WorkTarget.New(value, targetType, scope);
    }

    private static LoadReference? ToLoadReference(LoadReferenceDTO? payload) =>
        payload is null ? null : LoadReference.New(
            payload.Kind,
            payload.ExerciseId is { } exerciseId ? IdentifierMapper.ToExerciseId(exerciseId) : null,
            payload.MovementId is { } movementId ? IdentifierMapper.ToMovementId(movementId) : null,
            payload.Name);

    private static RepPhaseExecutionDetails? ToPhase(RepPhaseExecutionDetailsDTO? phase) =>
        phase is null ? null : RepPhaseExecutionDetails.New(phase.Intent, phase.DurationSeconds);

    private static RepPositionExecutionDetails ToPositionExecution(RepPositionExecutionDetailsDTO position)
    {
        ArgumentNullException.ThrowIfNull(position);
        return RepPositionExecutionDetails.New(IdentifierMapper.ToMovementExecutionPositionId(position.PositionId),
            position.Intent, position.DurationSeconds);
    }

    private static RestTarget ToRestTarget(RestPolicy? policy, int? seconds, int? minimumSeconds, int? maximumSeconds) =>
        RestTarget.New(policy ?? (seconds.HasValue ? RestPolicy.Fixed : RestPolicy.None), seconds, minimumSeconds, maximumSeconds);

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

    private static partial LoadReferenceDTO MapLoadReference(LoadReference reference);

    private static partial RestTargetGetDTO MapRestTarget(RestTarget target);

    private static partial RepExecutionDetailsDTO MapExecutionDetails(RepExecutionDetails details);
}
