using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.FromJson.Factory;

public abstract class BaseJsonImportFactory<TEntity, TJsonDto>(
    ISystemUserProvider userService,
    ISeedJsonSource? source) : IJsonSeedFactory<TEntity, TJsonDto> where TJsonDto : EntityImportData
{
    public string SeedFileName =>
        SeedFileNames.GetSeedFileNameForEntity(Entity);
    
    protected User SeedUser =>
        userService.GetSystemAdminUser("Seed");
    
    protected User GetActor(ImportExecutionOptions options) => options.Actor ?? SeedUser;

    protected static User GetDestinationOwner(ImportExecutionOptions options, EntityImportData data)
    {
        if (options.DestinationOwner is { } owner && owner.Id.Value == data.OwnerUserId) return owner;
        if (options is SeedExecutionOptions seedOptions && data.OwnerUserId is { } id &&
            seedOptions.DestinationOwners.TryGetValue(PRLab.Domain.Model.Value.Identifier.UserId.FromGuid(id), out var seedOwner))
            return seedOwner;
        throw new InvalidOperationException("An existing destination owner must be resolved before constructing the entity.");
    }

    protected abstract EntityType Entity { get; }

    public IReadOnlyList<TJsonDto> LoadSeedDtos()
    {
        return Deserialize((source ?? throw new InvalidOperationException("No initialization file source was configured.")).ReadJson(Entity));
    }

    public static IReadOnlyList<TJsonDto> Deserialize(string json)
    {
        var document = EntityImportJson.Read<TJsonDto>(json);
        return document.Items.Select(item => item.ParseError is { } error ? throw new System.Text.Json.JsonException(error)
            : EntityImportJson.ToSeedData(item, document.Defaults)).ToArray();
    }

    public static IReadOnlyList<TJsonDto> Deserialize(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        return Deserialize(reader.ReadToEnd());
    }

    public IReadOnlyList<EntityImportCandidate<TEntity>> CreateSeedItems(SeedExecutionOptions options)
    {
        return LoadSeedDtos()
            .Select(item => CreateImportCandidate(options, item))
            .ToList();
    }
    
    public abstract EntityImportCandidate<TEntity> CreateImportCandidate(ImportExecutionOptions options, TJsonDto seedDto);
    
    public abstract void Validate(TJsonDto seedDto);
}
