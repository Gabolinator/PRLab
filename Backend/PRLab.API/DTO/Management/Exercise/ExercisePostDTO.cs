using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Domain.Model.Value.Enum.System;
using System.ComponentModel.DataAnnotations;

namespace PRLab.API.DTO.Management.Exercise;

public sealed record ExercisePostDTO
{
    [Required, StringLength(150)]
    public required string Name { get; init; }

    public DescriptionPostDTO? Descriptor { get; init; }

    [Required, MinLength(1)]
    public IReadOnlyList<ExerciseStepPostDTO> Steps { get; init; } = [];

    public IReadOnlyList<string>? Aliases { get; init; }
    
    public required VisibilityScope Visibility { get; init; }
}
