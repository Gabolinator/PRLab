namespace PRLab.Application.Interface.DB.Seeding.Export;

public interface ISelectedEntityExporter<TEntity>
{
    string ImportFileName { get; }
    Task<string> ExportJsonAsync(IReadOnlyCollection<TEntity> entities, CancellationToken ct = default);
}
