using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.API.DTO.Management.Movement;

public sealed record MovementMusclePutDTO
{
    public required Guid MuscleId { get; init; }

    public required MuscleRole Role { get; init; }
}