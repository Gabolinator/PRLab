using PRLab.API.DTO.Shared.Muscle;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Muscle.Relation;
using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.API.DTO.Management.Muscle;

public sealed record MuscleGetDTO(
    Guid Id,
    string Name,
    string? LatinName,
    BodySection BodySection,
    DescriptionGetDTO Description,
    IReadOnlyList<MuscleFunctionGetDTO> Functions,
    IReadOnlyList<MuscleSummaryDTO> Antagonists)
{
    public IReadOnlyList<string> Aliases { get; init; } = [];
}
