using PRLab.Application.Models.Import;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

public sealed record SeedExecutionOptions : ImportExecutionOptions
{
    public new static SeedExecutionOptions Default => new();

    public new static SeedExecutionOptions FullReseed => new()
    {
        ActionOverride = ImportOperation.CreateOrUpdate,
        IgnoreSeedHistory = true,
        IgnoreTopLevelIds = true,
        IgnoreReferenceIds = true
    };

    public bool IgnoreSeedHistory { get; init; }
    public IReadOnlyDictionary<UserId, User> DestinationOwners { get; init; } = System.Collections.Immutable.ImmutableDictionary<UserId, User>.Empty;
}
