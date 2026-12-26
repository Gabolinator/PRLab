namespace PRLab.Domain.Model.Catalog;

public sealed class EntityCatalog<TId, TEntity>
{
    private readonly IReadOnlyCollection<TEntity> entities;
    private readonly IReadOnlyDictionary<TId, TEntity> entitiesById;
    private readonly IReadOnlyDictionary<string, TEntity[]> entitiesByNameKey;

    public EntityCatalog(
        IEnumerable<TEntity> entities,
        Func<TEntity, TId> idSelector,
        Func<TEntity, string> nameKeySelector)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(idSelector);
        ArgumentNullException.ThrowIfNull(nameKeySelector);

        var entityList = entities.ToList();

        this.entities = entityList;

        entitiesById = entityList.ToDictionary(idSelector);

        entitiesByNameKey = entityList.GroupBy(nameKeySelector).ToDictionary(group => group.Key, group => group.ToArray());
    }

    public IReadOnlyCollection<TEntity> GetAll()
    {
        return entities;
    }

    public bool TryGetById(TId id, out TEntity? entity)
    {
        return entitiesById.TryGetValue(id, out entity);
    }

    public bool TryGetByNameKey(string nameKey, out TEntity? entity)
    {
        if (string.IsNullOrWhiteSpace(nameKey))
        {
            entity = default;
            return false;
        }

        if (entitiesByNameKey.TryGetValue(nameKey, out var matches))
        {
            if (matches.Length > 1)
                throw new InvalidOperationException($"Name key '{nameKey}' is ambiguous in the catalog.");
            entity = matches[0];
            return true;
        }
        entity = default;
        return false;
    }

    public TEntity GetRequiredById(TId id)
    {
        if (entitiesById.TryGetValue(id, out var entity))
        {
            return entity;
        }

        throw new InvalidOperationException(
            $"Entity with id '{id}' was not found in catalog.");
    }

    public TEntity GetRequiredByNameKey(string nameKey)
    {
        if (TryGetByNameKey(nameKey, out var entity) && entity is not null)
        {
            return entity;
        }

        throw new InvalidOperationException(
            $"Entity with name key '{nameKey}' was not found in catalog.");
    }
}