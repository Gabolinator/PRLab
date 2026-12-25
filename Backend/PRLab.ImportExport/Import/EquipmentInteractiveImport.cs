using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.Import;

public sealed class EquipmentInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    private readonly EquipmentImportPipeline pipeline = new(dbOptions, userService, logger);

    public async Task<EquipmentImportPreview> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default)
    {
        var result = await pipeline.PreviewAsync(json, options, ct);
        return new EquipmentImportPreview(result.Items.Select(Map).ToArray(), result.Errors);
    }

    public async Task<EquipmentImportExecutionResult> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default)
    {
        var result = await pipeline.ExecuteAsync(json, options, selectedItemIds, ct);
        return new EquipmentImportExecutionResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static EquipmentImportItem Map(SeedImportItem<EquipmentSeedJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, item.Input, item.EffectiveAction, item.Status,
        MapSnapshot(item.Existing), MapSnapshot(item.Resolved), item.ChangedFields, item.Errors);

    private static EquipmentImportSnapshot? MapSnapshot(SeedImportSnapshot<EquipmentSeedJsonDto>? snapshot) =>
        snapshot is null ? null : new EquipmentImportSnapshot(snapshot.Entity, snapshot.Translations);

    private sealed class EquipmentImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveSeedImport<Equipment, EquipmentSeedJsonDto>(dbOptions, userService, logger)
    {
        protected override string EntityName => "Equipment";
        protected override BaseJsonSeedFactory<Equipment, EquipmentSeedJsonDto> CreateFactory(ISeedJsonSource source) => new JsonEquipmentSeedFactory(UserService, source);
        protected override SeedImportIdentity Identity(EquipmentSeedJsonDto dto) => new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        protected override EquipmentSeedJsonDto ToDto(Equipment entity) => EquipmentSeedJsonDto.FromEquipment(entity);
        protected override Task<Equipment?> FindExistingAsync(PRLabPgDBContext db, Equipment entity, bool track, CancellationToken ct) =>
            EquipmentSeedUpsert.FindExistingAsync(db, entity, track, ct);
        protected override Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct) =>
            db.Equipments.AnyAsync(entity => entity.Id == EquipmentId.FromGuid(id), ct);
        protected override SeedImportStatus DetermineAndApply(SeedItem<Equipment> item, Equipment? existing, Func<User> seedUser) =>
            EquipmentSeedUpsert.DetermineAndApply(item, existing, seedUser);
        protected override Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<Equipment> item, Equipment? existing, Func<User> seedUser, CancellationToken ct) =>
            EquipmentSeedUpsert.ApplyAsync(db, item, existing, seedUser, ct);

        protected override IReadOnlyList<string> FindEntityChangedFields(EquipmentSeedJsonDto before, EquipmentSeedJsonDto after)
        {
            var fields = new List<string>();
            if (!before.SupportedConfigurationTypes.SequenceEqual(after.SupportedConfigurationTypes))
            {
                fields.Add(nameof(Equipment.SupportedConfigurationTypes));
            }
            if (!before.Aliases.SequenceEqual(after.Aliases))
            {
                fields.Add(nameof(Equipment.Aliases));
            }
            return fields;
        }
    }
}
