namespace PRLab.Application.Interface.DB.Seeding.Export;

public interface ISeedDataExportOrchestrator
{
    Task<string> ExportJsonAsync(string target, CancellationToken ct = default);
    IReadOnlySet<string> GetSupportedTargets();
    string GetSeedFileName(string target);
}
