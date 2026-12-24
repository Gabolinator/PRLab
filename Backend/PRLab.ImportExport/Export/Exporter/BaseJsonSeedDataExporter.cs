using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson;

namespace PRLab.ImportExport.Export.Exporter;

public abstract class BaseJsonSeedDataExporter<TEntity, TSeedDto> : ISeedDataExporter, ISelectedSeedExporter<TEntity>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };
    
    public string SeedFileName => SeedFileNames.GetSeedFileNameForEntity(Entity);

    public string Target => SeedReferences.GetEntityAlias(Entity);
    
    public abstract EntityType Entity { get;}
    
    public async Task<string> ExportJsonAsync(CancellationToken ct = default)
    {
        var entities = await LoadAllAsync(ct);
        return await ExportJsonAsync(entities, ct);
    }

    public async Task<string> ExportJsonAsync(IReadOnlyCollection<TEntity> entities, CancellationToken ct = default)
    {
        var seedDtos = await CreateSeedDtosAsync(entities, ct);
        return Serialize(seedDtos);
    }

    protected static string Serialize(IReadOnlyList<TSeedDto> seedDtos) =>
        JsonSerializer.Serialize(seedDtos, JsonOptions);

    protected abstract Task<IReadOnlyCollection<TEntity>> LoadAllAsync(CancellationToken ct);
    protected abstract Task<IReadOnlyList<TSeedDto>> CreateSeedDtosAsync(IReadOnlyCollection<TEntity> entities, CancellationToken ct);
}