using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Import;

namespace PRLab.Management.Web.Common.Import;

public interface ISeedImportAdapter
{
    EntityType EntityType { get; }
    Task<ImportPreview> PreviewAsync(string json, SeedImportMode mode, CancellationToken ct);
    Task<ImportBatch> ExecuteAsync(string json, SeedImportMode mode, IReadOnlyCollection<string> ids, CancellationToken ct);
    void Refresh(IDispatcher dispatcher);
}
