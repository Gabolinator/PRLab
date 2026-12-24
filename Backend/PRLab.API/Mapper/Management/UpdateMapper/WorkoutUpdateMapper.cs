using PRLab.API.DTO.Management.Workout;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

public static class WorkoutUpdateMapper
{
    public static WorkoutUpdate ToUpdate(WorkoutPutDTO payload) => new()
    {
        Name = payload.Name,
        Description = payload.Description is { } description ? DescriptionUpdateMapper.ToUpdate(description) : null,
        ClearDescription = payload.WasDescriptionProvided && payload.Description is null,
        EstimatedDuration = payload.EstimatedDuration,
        WasEstimatedDurationProvided = payload.WasEstimatedDurationProvided
    };
}
