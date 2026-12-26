using System.Text;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.Export;

public sealed class ImportJsonDatasetFormat(IServiceProvider services) : IDatasetExportFormat
{
    public ExportFormatCapability Capability { get; } = new("import-json", "Import JSON", ".import.json", "application/json",
        [EntityType.Equipment, EntityType.MovementCategory, EntityType.Muscle, EntityType.Movement, EntityType.Exercise, EntityType.Workout]);

    public async Task<byte[]> ConvertAsync<TEntity>(IReadOnlyCollection<TEntity> entities, CancellationToken ct)
    {
        var exporter = services.GetRequiredService<ISelectedEntityExporter<TEntity>>();
        return Encoding.UTF8.GetBytes(await exporter.ExportJsonAsync(entities, ct));
    }
}
