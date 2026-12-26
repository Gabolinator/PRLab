using PRLab.Application.Models.Import;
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

using PRLab.Infrastructure.DB.Query;

namespace PRLab.ImportExport.Import;

public sealed class EquipmentInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public async Task<EquipmentImportPreview> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct = default)
    {
        var result = await new EquipmentImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);
        return new EquipmentImportPreview(result.Items.Select(Map).ToArray(), result.Errors);
    }

    public async Task<EquipmentImportExecutionResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default)
    {
        var result = await new EquipmentImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);
        return new EquipmentImportExecutionResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    public async Task<EquipmentImportPreview> PreviewAsync(EntityImportDocument<EquipmentImportJsonDto> document, ImportExecutionOptions options, CancellationToken ct = default)
    {
        var result = await new EquipmentImportPipeline(dbOptions, userService, logger).PreviewAsync(document, options, ct);
        return new EquipmentImportPreview(result.Items.Select(Map).ToArray(), result.Errors);
    }

    public async Task<EquipmentImportExecutionResult> ExecuteAsync(EntityImportDocument<EquipmentImportJsonDto> document, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default)
    {
        var result = await new EquipmentImportPipeline(dbOptions, userService, logger).ExecuteAsync(document, options, selectedItemIds, ct);
        return new EquipmentImportExecutionResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static EquipmentImportItem Map(EntityImportItem<EquipmentImportJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, item.Input, item.EffectiveAction, item.Status,
        MapSnapshot(item.Existing), MapSnapshot(item.Resolved), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static EquipmentImportSnapshot? MapSnapshot(EntityImportSnapshot<EquipmentImportJsonDto>? snapshot) =>
        snapshot is null ? null : new EquipmentImportSnapshot(snapshot.Entity, snapshot.Translations);

    private sealed class EquipmentImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveEntityImport<Equipment, EquipmentImportJsonDto>(dbOptions, userService, logger)
    {
        protected override string EntityName => "Equipment";
        protected override BaseJsonImportFactory<Equipment, EquipmentImportJsonDto> CreateFactory() => new JsonEquipmentImportFactory(UserService, null);
        protected override EntityImportIdentity Identity(EquipmentImportJsonDto dto) => new(dto.Id, dto.Name, dto.NameKey, dto.Action);
        protected override EquipmentImportJsonDto ToDto(Equipment entity) => EquipmentImportJsonDto.FromEquipment(entity);
        protected override Task<Equipment?> FindByNameAsync(PRLabPgDBContext db, string nameKey, bool track, CancellationToken ct) =>
            (track ? db.Equipments.ForFullWrite() : db.Equipments.ForFullRead()).WithAliases().SingleOrDefaultAsync(entity => entity.NameKey == nameKey, ct);
        protected override Task<Equipment?> FindByIdAsync(PRLabPgDBContext db, Guid id, bool track, CancellationToken ct) =>
            (track ? db.Equipments.ForFullWrite() : db.Equipments.ForFullRead()).WithAliases().SingleOrDefaultAsync(entity => entity.Id == EquipmentId.FromGuid(id), ct);
        protected override EntityImportStatus DetermineAndApply(EntityImportCandidate<Equipment> item, Equipment? existing, Func<User> seedUser) =>
            EquipmentImportUpsert.DetermineAndApply(item, existing, seedUser);
        protected override Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<Equipment> item, Equipment? existing, Func<User> seedUser, CancellationToken ct) =>
            EquipmentImportUpsert.ApplyAsync(db, item, existing, seedUser, ct);

        protected override IReadOnlyList<string> FindEntityChangedFields(EquipmentImportJsonDto before, EquipmentImportJsonDto after)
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
