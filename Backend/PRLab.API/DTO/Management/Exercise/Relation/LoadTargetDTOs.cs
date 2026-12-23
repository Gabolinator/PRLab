using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;

namespace PRLab.API.DTO.Management.Exercise.Relation;

public sealed record LoadTargetGetDTO(
    decimal? Value,
    LoadTargetType Type,
    LoadUnit? Unit,
    LoadReferenceDTO? LoadReference = null,
    int? ReferenceRepMax = null);

public sealed record LoadReferenceDTO(LoadReferenceKind Kind, Guid? ExerciseId = null, Guid? MovementId = null, string? Name = null);

public sealed record LoadTargetPostDTO
{
    public decimal? Value { get; init; }

    public required LoadTargetType Type { get; init; }

    public LoadUnit? Unit { get; init; }
    public LoadReferenceDTO? LoadReference { get; init; }
    public int? ReferenceRepMax { get; init; }
}

public sealed record LoadTargetPutDTO
{
    public decimal? Value { get; init; }

    public required LoadTargetType Type { get; init; }

    public LoadUnit? Unit { get; init; }
    public LoadReferenceDTO? LoadReference { get; init; }
    public int? ReferenceRepMax { get; init; }
}
