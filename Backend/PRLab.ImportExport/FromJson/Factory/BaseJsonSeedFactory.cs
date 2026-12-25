using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Factory;

public abstract class BaseJsonSeedFactory<TEntity, TJsonDto>(
    ISystemUserProvider userService,
    ISeedJsonSource source) : IJsonSeedFactory<TEntity, TJsonDto>
{
    public string SeedFileName =>
        SeedFileNames.GetSeedFileNameForEntity(Entity);
    
    protected User SeedUser =>
        userService.GetSystemAdminUser("Seed");
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    private static readonly Lazy<HashSet<string>> JsonPropertyNames = new(() =>
    {
        var contract = JsonOptions.GetTypeInfo(typeof(TJsonDto));
        var comparer = JsonOptions.PropertyNameCaseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        return contract.Properties
            .Where(property => property.Get is not null || property.Set is not null)
            .Select(property => property.Name)
            .ToHashSet(comparer);
    });
    
    protected abstract EntityType Entity { get; }

    public IReadOnlyList<TJsonDto> LoadSeedDtos()
    {
        return Deserialize(source.ReadJson(Entity));
    }

    public static IReadOnlyList<TJsonDto> Deserialize(string json)
    {
        var seedDtos = JsonSerializer.Deserialize<IReadOnlyList<TJsonDto>>(
            json,
            JsonOptions);

        return seedDtos ?? [];
    }

    public static IReadOnlyList<TJsonDto> Deserialize(Stream stream)
    {
        return JsonSerializer.Deserialize<IReadOnlyList<TJsonDto>>(stream, JsonOptions) ?? [];
    }

    public static JsonDocument ParseSeedDocument(string json) =>
        JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = JsonOptions.AllowTrailingCommas,
            CommentHandling = JsonOptions.ReadCommentHandling
        });

    public static TJsonDto? DeserializeItem(JsonElement element) =>
        element.Deserialize<TJsonDto>(JsonOptions);

    internal static IReadOnlyList<string> FindUnexpectedProperties(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        return element.EnumerateObject()
            .Select(property => property.Name)
            .Where(name => !JsonPropertyNames.Value.Contains(name))
            .Distinct(JsonPropertyNames.Value.Comparer)
            .ToArray();
    }

    public IReadOnlyList<SeedItem<TEntity>> CreateSeedItems(SeedExecutionOptions options)
    {
        return LoadSeedDtos()
            .Select(item => ToSeedItem(options, item))
            .ToList();
    }
    
    public abstract SeedItem<TEntity> ToSeedItem(SeedExecutionOptions options, TJsonDto seedDto);
    
    public abstract void Validate(TJsonDto seedDto);
}
