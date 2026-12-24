namespace PRLab.Application.Interface.DB.Seeding.Export;

public interface ISelectedSeedExporter<TEntity>
{
    string SeedFileName { get; }
    Task<string> ExportJsonAsync(IReadOnlyCollection<TEntity> entities, CancellationToken ct = default);
}
