using Microsoft.Extensions.Logging;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Utilities;

namespace PRLab.Application.Models.DB.Seeding.Catalog;

public abstract class BaseSeedCatalog<TId, TEntity>(EntityCatalog<TId, TEntity> catalog) where TId : struct
{
    protected EntityCatalog<TId, TEntity> Catalog { get; } = catalog;
    
    public virtual TEntity GetRequiredByName(string name, ILogger? logger = null)
    {
        var namekey = FormatingUtilities.NormalizeNameKey(name);
        logger?.LogInformation($"Getting entity {name}- with name key {namekey}");
        
        return Catalog.GetRequiredByNameKey(namekey);
    }

    public virtual TEntity GetRequiredByNameKey(string namekey, ILogger? logger = null)
    {
        logger?.LogInformation($"Getting entity name key {namekey}");
        return Catalog.GetRequiredByNameKey(namekey);
    }
    
    public virtual bool TryGetByName(string name, out TEntity? entity)
    {
        return Catalog.TryGetByNameKey(
            FormatingUtilities.NormalizeNameKey(name),
            out entity);
    }

    public virtual TEntity GetRequiredById(TId id)
    {
        return Catalog.GetRequiredById(id);
    }

    public TEntity ResolveReference(TId? id, string? nameKey, string? name, bool ignoreId)
    {
        var normalizedName = string.IsNullOrWhiteSpace(name) ? null : FormatingUtilities.NormalizeNameKey(name);
        if (normalizedName is not null && !string.IsNullOrWhiteSpace(nameKey) && normalizedName != nameKey)
            throw new InvalidOperationException($"Reference name '{name}' does not match its normalized name '{nameKey}'.");

        var key = string.IsNullOrWhiteSpace(nameKey) ? normalizedName : nameKey;
        if (!ignoreId && id is { } identifier && Catalog.TryGetById(identifier, out var identified))
        {
            if (key is not null && (!Catalog.TryGetByNameKey(key, out var named) || !EqualityComparer<TEntity>.Default.Equals(named, identified)))
                throw new InvalidOperationException($"Reference identifier '{identifier}' conflicts with name '{key}'.");
            return identified!;
        }

        if (key is not null) return GetRequiredByNameKey(key);
        throw new InvalidOperationException($"Unable to resolve reference '{id}' without a destination name.");
    }

    public IReadOnlyCollection<TEntity> GetAll()
    {
        return Catalog.GetAll();
    }
}
