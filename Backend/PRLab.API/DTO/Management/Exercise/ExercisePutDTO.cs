using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Exercise.Relation;
using System.ComponentModel.DataAnnotations;

namespace PRLab.API.DTO.Management.Exercise;

public sealed record ExercisePutDTO
{
    [Required, StringLength(150)]
    public required string Name { get; init; }

    public DescriptionPutDTO? Description { get; init; }

    [MinLength(1)]
    public IReadOnlyList<ExerciseStepPutDTO>? Blocks { get; init; }

    public IReadOnlyList<string>? Aliases { get; init; }
}
