using System.ComponentModel.DataAnnotations;

namespace PRLab.API.DTO.Management.Muscle.Relation;

public sealed record MuscleAntagonistsPutDTO
{
    [Required]
    public IReadOnlyList<Guid> AntagonistIds { get; init; } = [];
}