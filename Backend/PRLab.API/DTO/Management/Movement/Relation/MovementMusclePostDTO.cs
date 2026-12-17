using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementMusclePostDTO
{
    public required Guid MuscleId { get; init; }

    public required MuscleRole Role { get; init; }
}