using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson;

namespace PRLab.ImportExport.Export.Exporter;

public abstract class BaseJsonSeedDataExporter<TSeedDto> : ISeedDataExporter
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
        var seedDtos = await CreateSeedDtosAsync(ct);
        return Serialize(seedDtos);
    }

    protected static string Serialize(IReadOnlyList<TSeedDto> seedDtos) =>
        JsonSerializer.Serialize(seedDtos, JsonOptions);

    protected abstract Task<IReadOnlyList<TSeedDto>> CreateSeedDtosAsync(CancellationToken ct);
}