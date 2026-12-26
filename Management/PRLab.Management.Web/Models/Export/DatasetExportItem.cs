using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Import;

namespace PRLab.Management.Web.Models.Export;

public sealed class DatasetExportItem(ImportTarget target, ExportFormatCapability format)
{
    public ImportTarget Target { get; } = target;
    public bool Selected { get; set; }
    public DataOrigin? Origin { get; set; }
    public string Owner { get; set; } = "";
    public VisibilityScope? Visibility { get; set; }
    public string FileName { get; set; } = target.ImportFileName.Replace(".import.json", format.Extension, StringComparison.Ordinal);
    public int? Count { get; set; }
    public string? Result { get; set; }
    public bool SupportsFilters => Target.EntityType != EntityType.Muscle;
    public bool ValidOwner => string.IsNullOrWhiteSpace(Owner) || Guid.TryParse(Owner, out var id) && id != Guid.Empty;

    public DatasetExportDTO Request(string format) => new()
    {
        EntityType = Target.EntityType,
        Format = format,
        Origin = Origin,
        OwnerUserId = Guid.TryParse(Owner, out var owner) ? owner : null,
        Visibility = Visibility
    };
}
