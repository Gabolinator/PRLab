using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Exercise.Relation;

namespace PRLab.API.DTO.Management.Exercise;

public sealed record ExercisePutDTO
{
    public required string Name { get; init; }

    public DescriptionPutDTO? Description { get; init; }

    public IReadOnlyList<ExerciseStepPutDTO>? Blocks { get; init; }
}