using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Common.Logging;

namespace PRLab.ImportExport.Export;

public sealed class SeedDataExportOrchestrator(
    IEnumerable<ISeedDataExporter> exporters) : ISeedDataExportOrchestrator
{
    
    private readonly IReadOnlyDictionary<string, ISeedDataExporter> exportersByTarget =
        exporters.ToDictionary(
            exporter => exporter.Target,
            exporter => exporter,
            StringComparer.OrdinalIgnoreCase);
    
    public Task<string> ExportJsonAsync(
        string target,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            throw new ArgumentException("Export target cannot be empty.", nameof(target));
        }

        var exporter = exporters
            .FirstOrDefault(exporter =>
                string.Equals(exporter.Target, target, StringComparison.OrdinalIgnoreCase));

        if (exporter is null)
        {
            var availableTargets = exporters
                .Select(exporter => exporter.Target)
                .OrderBy(exportTarget => exportTarget)
                .ToList();

            throw new InvalidOperationException(
                $"Unknown seed export target '{target}'. Available targets: {string.Join(", ", availableTargets)}.");
        }

        return exporter.ExportJsonAsync(ct);
    }
    
    public IReadOnlySet<string> GetSupportedTargets()
    {
        return exportersByTarget.Keys
            .OrderBy(target => target)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
    
    public string GetSeedFileName(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            throw new ArgumentException("Export target cannot be empty.", nameof(target));
        }

        if (!exportersByTarget.TryGetValue(target.Trim(), out var exporter))
        {
            throw new InvalidOperationException(
                $"Unknown seed export target '{target}'.");
        }

        return exporter.SeedFileName;
    }
}