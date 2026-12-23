namespace PRLab.API.DTO.Management.Exercise.Relation;

using PRLab.Domain.Model.Value.Enum.Prescription.Rest;

public sealed record RestTargetGetDTO(
    int? Seconds,
    RestPolicy Policy = RestPolicy.None,
    int? MinimumSeconds = null,
    int? MaximumSeconds = null);

public sealed record RestTargetPostDTO
{
    public int? Seconds { get; init; }
    public RestPolicy? Policy { get; init; }
    public int? MinimumSeconds { get; init; }
    public int? MaximumSeconds { get; init; }
}

public sealed record RestTargetPutDTO
{
    public int? Seconds { get; init; }
    public RestPolicy? Policy { get; init; }
    public int? MinimumSeconds { get; init; }
    public int? MaximumSeconds { get; init; }
}
