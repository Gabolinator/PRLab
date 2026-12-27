using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Dtos.Movement;
using PRLab.ImportExport.FromJson.Dtos.Muscle;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.FromJson;

public sealed record EntityImportSource(Guid? Id, DataOrigin Origin, Guid? OwnerUserId, VisibilityScope? VisibilityScope);

public sealed record EntityCreationPreferences(DataOrigin? Origin = null, Guid? OwnerUserId = null, VisibilityScope? VisibilityScope = null);

public sealed record EntityImportDefaults(ImportOperation? Operation = null, EntityCreationPreferences? Creation = null);

public sealed record EntityImportEntry<TData>(TData Data, EntityImportSource? Source = null,
    ImportOperation? Operation = null, EntityCreationPreferences? Creation = null, Guid? UpdateTargetId = null, VisibilityScope? UpdateVisibility = null)
    where TData : EntityImportData
{
    [JsonIgnore] internal string? ParseError { get; init; }
    [JsonIgnore] internal string? OriginalJson { get; init; }
}

public sealed record EntityImportDocument<TData>(string Format, int Version, EntityType EntityType,
    IReadOnlyList<EntityImportEntry<TData>> Items, EntityImportDefaults? Defaults = null, string? SourceName = null)
    where TData : EntityImportData;

public static class EntityImportJson
{
    public const string Format = "prlab-import";
    public const int Version = 1;

    private static readonly JsonSerializerOptions Options = CreateOptions();

    public static EntityType EntityTypeFor<TData>() where TData : EntityImportData => typeof(TData) switch
    {
        var type when type == typeof(EquipmentImportJsonDto) => EntityType.Equipment,
        var type when type == typeof(MovementCategoryImportJsonDto) => EntityType.MovementCategory,
        var type when type == typeof(MuscleImportJsonDto) => EntityType.Muscle,
        var type when type == typeof(MovementImportJsonDto) => EntityType.Movement,
        var type when type == typeof(ExerciseImportJsonDto) => EntityType.Exercise,
        var type when type == typeof(WorkoutImportJsonDto) => EntityType.Workout,
        _ => throw new NotSupportedException($"Unsupported import data type '{typeof(TData).Name}'.")
    };

    public static EntityImportDocument<TData> Read<TData>(string json) where TData : EntityImportData
    {
        var raw = JsonSerializer.Deserialize<RawDocument>(json, Options)
            ?? throw new JsonException("Import document is empty.");
        if (raw.Items is null) throw new JsonException("Import document must contain an items array.");
        var entries = raw.Items.Select(ReadEntry<TData>).ToArray();
        var document = new EntityImportDocument<TData>(raw.Format, raw.Version, raw.EntityType, entries, raw.Defaults, raw.SourceName);
        Validate(document);
        return document;
    }

    private static EntityImportEntry<TData> ReadEntry<TData>(JsonElement element) where TData : EntityImportData
    {
        try
        {
            var entry = element.Deserialize<EntityImportEntry<TData>>(Options);
            if (entry?.Data is null) throw new JsonException("The import entry must contain entity data.");
            return entry with { OriginalJson = element.GetRawText() };
        }
        catch (JsonException exception)
        {
            return new EntityImportEntry<TData>(null!) { OriginalJson = element.GetRawText(), ParseError = exception.Message };
        }
    }

    public static void Validate<TData>(EntityImportDocument<TData> document) where TData : EntityImportData
    {
        if (document.Format != Format || document.Version != Version)
            throw new JsonException("Unsupported import document format or version.");
        if (document.EntityType != EntityTypeFor<TData>())
            throw new JsonException("Import document entity type does not match the selected entity type.");
        if (document.Items is null || document.Items.Any(item => item is null || item.Data is null && item.ParseError is null))
            throw new JsonException("Import document must contain valid entity entries.");
    }

    public static string Write<TData>(EntityImportDocument<TData> document) where TData : EntityImportData
    {
        Validate(document);
        return JsonSerializer.Serialize(document, Options);
    }

    public static string CalculateSourceFingerprint<TData>(TData data) where TData : EntityImportData =>
        PRLab.Common.Utilities.ContentFingerprintCalculator.Calculate(JsonSerializer.Serialize(data, Options));

    public static EntityImportDocument<TData> FromEntities<TData>(IReadOnlyList<TData> entities) where TData : EntityImportData =>
        new(Format, Version, EntityTypeFor<TData>(), entities.Select(data => new EntityImportEntry<TData>(data,
            new EntityImportSource(data.Id, data.Origin, data.OwnerUserId, data.VisibilityScope), data.Action)).ToArray());

    public static TData ToSeedData<TData>(EntityImportEntry<TData> entry, EntityImportDefaults? defaults) where TData : EntityImportData
    {
        var origin = entry.Creation?.Origin ?? defaults?.Creation?.Origin ?? DataOrigin.BuiltIn;
        return (TData)(entry.Data with
        {
            Id = origin == DataOrigin.BuiltIn ? entry.Source?.Id : null,
            NameKey = PRLab.Domain.Utilities.FormatingUtilities.NormalizeNameKey(entry.Data.Name),
            Origin = origin,
            OwnerUserId = entry.Creation?.OwnerUserId ?? defaults?.Creation?.OwnerUserId,
            VisibilityScope = entry.Creation?.VisibilityScope ?? defaults?.Creation?.VisibilityScope ?? (origin == DataOrigin.BuiltIn ? VisibilityScope.Public : null),
            Action = entry.Operation ?? defaults?.Operation ?? ImportOperation.CreateIfMissing
        });
    }

    private sealed record RawDocument(string Format, int Version, EntityType EntityType,
        IReadOnlyList<JsonElement> Items, EntityImportDefaults? Defaults, string? SourceName);

    private static JsonSerializerOptions CreateOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            if (type.Type == typeof(PRLab.ImportExport.FromJson.Dtos.Exercise.ExerciseStepsImportJsonDto))
            {
                var sideExecution = type.Properties.Single(property => property.Name == "sideExecution");
                sideExecution.ShouldSerialize = (instance, value) =>
                    value is not null || ((PRLab.ImportExport.FromJson.Dtos.Exercise.ExerciseStepsImportJsonDto)instance).WasSideExecutionProvided;

            }

            if (!typeof(EntityImportData).IsAssignableFrom(type.Type)) return;
            var metadata = new[] { nameof(EntityImportData.Id), nameof(EntityImportData.Origin), nameof(EntityImportData.OwnerUserId),
                nameof(EntityImportData.VisibilityScope), nameof(EntityImportData.Action), nameof(EntityImportData.NameKey) };
            foreach (var property in type.Properties.Where(property => metadata.Contains(property.Name, StringComparer.OrdinalIgnoreCase)).ToArray())
                type.Properties.Remove(property);
        });
        return new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            TypeInfoResolver = resolver,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
        };
    }
}
