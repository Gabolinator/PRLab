using PRLab.Domain.Model.Entity;

namespace PRLab.Application.Models.Import;

public record ImportExecutionOptions
{
    public static ImportExecutionOptions Default => new();

    public static ImportExecutionOptions FullReseed => new()
    {
        ActionOverride = ImportOperation.CreateOrUpdate,
        IgnoreTopLevelIds = true,
        IgnoreReferenceIds = true
    };

    public User? Actor { get; init; }

    public User? DestinationOwner { get; init; }

    public string? SourceName { get; init; }

    public string? SourceFingerprint { get; init; }
    public LoadReferenceCatalogs? LoadReferences { get; init; }

    public ImportOperation? ActionOverride { get; init; }

    public bool IgnoreTopLevelIds { get; init; }

    public bool IgnoreReferenceIds { get; init; }

    public ImportOperation ResolveAction(ImportOperation action)
    {
        return ActionOverride ?? action;
    }
}
