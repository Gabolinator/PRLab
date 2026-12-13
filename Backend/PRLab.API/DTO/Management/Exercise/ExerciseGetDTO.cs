using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Exercise;

public sealed record ExerciseGetDTO(
    ExerciseId Id,
    string Name,
    DescriptionGetDTO? Description,
    IReadOnlyList<ExerciseStepGetDTO> Blocks,
    VisibilityScope Visibility)
{
    public IReadOnlyList<string> Aliases { get; init; } = [];
}
