using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

public static class ExerciseUpdateMapper
{
    public static ExerciseUpdate ToUpdate(
        Exercise exercise,
        ExercisePutDTO payload,
        User? activeUser = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        ArgumentNullException.ThrowIfNull(payload);

        return new ExerciseUpdate
        {
            Name = payload.Name,
            Description = payload.Description is null
                ? null
                : DescriptionUpdateMapper.ToUpdate(payload.Description),
            Steps = payload.Blocks?.OrderBy(block => block.Sequence)
                .Select(ToBlockUpdate)
                .ToList(),
            UpdatedBy = activeUser
        };
    }

    private static ExerciseStepUpdate ToBlockUpdate(ExerciseStepPutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return new ExerciseStepUpdate
        {
            MovementId = payload.MovementId,
            Sequence = payload.Sequence,
            Target = ExerciseMapper.ToWorkTarget(payload.Target),
            LoadTarget = ExerciseMapper.ToLoadTarget(payload.LoadTarget),
            RestBetweenReps = ExerciseMapper.ToRestTarget(payload.RestBetweenReps),
            TransitionAfterStep = ExerciseMapper.ToRestTarget(payload.TransitionAfterStep),
            ExecutionDetails = ExerciseMapper.ToRepExecutionDetails(payload.ExecutionDetails),
            WasExecutionDetailsProvided = payload.WasExecutionDetailsProvided,
            Id = payload.Id,
            EquipmentConfigurations = payload.EquipmentConfigurations?.Select(configuration => configuration.ToDomain()).ToArray(),
            AssistanceConfigurations = payload.AssistanceConfigurations
        };
    }
}
