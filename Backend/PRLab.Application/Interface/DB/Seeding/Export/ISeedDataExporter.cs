namespace PRLab.Application.Interface.DB.Seeding.Export;

public interface ISeedDataExporter
{
    string Target { get; }
    string SeedFileName { get; }
    Task<string> ExportJsonAsync(CancellationToken ct = default);
}
