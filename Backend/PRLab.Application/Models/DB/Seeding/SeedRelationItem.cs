using PRLab.Application.Models.Import;
namespace PRLab.Application.Models.DB.Seeding;

public sealed record SeedRelationItem(
    string SourceKey,
    string TargetKey,
    ImportOperation Action = ImportOperation.CreateIfMissing);
    
public sealed record SeedRelationItem<TId>(
    TId SourceId,
    TId TargetId,
    ImportOperation Action = ImportOperation.CreateIfMissing);