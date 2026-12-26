using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Export.Exporter;

public abstract class BaseJsonEntityDataExporter<TEntity, TImportDto> : ISeedDataExporter, ISelectedEntityExporter<TEntity> where TImportDto : EntityImportData
{
    public string SeedFileName => SeedFileNames.GetSeedFileNameForEntity(Entity);
    public string ImportFileName => SeedFileName.Replace(".seed.json", ".import.json", StringComparison.Ordinal);

    public string Target => SeedReferences.GetEntityAlias(Entity);
    
    public abstract EntityType Entity { get;}
    
    public async Task<string> ExportJsonAsync(CancellationToken ct = default)
    {
        var entities = await LoadAllAsync(ct);
        return Serialize(await CreateImportDtosAsync(entities, ct));
    }

    public async Task<string> ExportJsonAsync(IReadOnlyCollection<TEntity> entities, CancellationToken ct = default)
    {
        var importDtos = await CreateImportDtosAsync(entities, ct);
        var document = EntityImportJson.FromEntities(importDtos);
        return EntityImportJson.Write(document with { Items = document.Items.Select(item => item with { Operation = PRLab.Application.Models.Import.ImportOperation.Create }).ToArray() });
    }

    protected static string Serialize(IReadOnlyList<TImportDto> importDtos)
    {
        var document = EntityImportJson.FromEntities(importDtos);
        return EntityImportJson.Write(document with
        {
            Defaults = new EntityImportDefaults(Creation: new EntityCreationPreferences(DataOrigin.BuiltIn, VisibilityScope: VisibilityScope.Public)),
            Items = document.Items.Select(item => item.Data.Origin == DataOrigin.BuiltIn ? item : item with
            {
                Creation = new EntityCreationPreferences(item.Data.Origin, item.Data.OwnerUserId, item.Data.VisibilityScope)
            }).ToArray()
        });
    }

    protected abstract Task<IReadOnlyCollection<TEntity>> LoadAllAsync(CancellationToken ct);
    protected abstract Task<IReadOnlyList<TImportDto>> CreateImportDtosAsync(IReadOnlyCollection<TEntity> entities, CancellationToken ct);
}