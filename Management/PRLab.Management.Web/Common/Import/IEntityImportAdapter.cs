using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Import;

namespace PRLab.Management.Web.Common.Import;

public interface IEntityImportAdapter
{
    EntityType EntityType { get; }
    Task<ImportPreview> PreviewAsync(string json, EntityImportMode mode, CancellationToken ct);
    Task<ImportBatch> ExecuteAsync(string json, EntityImportMode mode, IReadOnlyCollection<string> ids, CancellationToken ct);
    void Refresh(IDispatcher dispatcher);
}
