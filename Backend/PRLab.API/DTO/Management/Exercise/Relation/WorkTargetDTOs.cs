using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.API.DTO.Management.Exercise.Relation;

public sealed record WorkTargetGetDTO(
    decimal Value,
    WorkTargetType TargetType,
    WorkTargetScope Scope = WorkTargetScope.Total);

public sealed record WorkTargetPostDTO
{
    public required decimal Value { get; init; }

    public required WorkTargetType TargetType { get; init; }
    public WorkTargetScope Scope { get; init; } = WorkTargetScope.Total;
}

public sealed record WorkTargetPutDTO
{
    public required decimal Value { get; init; }

    public required WorkTargetType TargetType { get; init; }
    public WorkTargetScope Scope { get; init; } = WorkTargetScope.Total;
}
