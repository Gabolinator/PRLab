namespace PRLab.Application.Models.Import;

public sealed record EntityImportCandidate<TEntity>(
    string Key,
    TEntity Entity,
    ImportOperation Action = ImportOperation.CreateIfMissing);

public enum ImportOperation
{
    CreateIfMissing,
    CreateOrUpdate,
    Ignore,
    Create,
    Update
}