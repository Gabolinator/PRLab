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

public sealed class MovementCategoryInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    public Task<EntityImportPreview<MovementCategoryImportJsonDto>> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct = default) =>
        new MovementCategoryImportPipeline(dbOptions, userService, logger).PreviewAsync(json, options, ct);

    public Task<EntityImportExecutionResult<MovementCategoryImportJsonDto>> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new MovementCategoryImportPipeline(dbOptions, userService, logger).ExecuteAsync(json, options, selectedItemIds, ct);

    public Task<EntityImportPreview<MovementCategoryImportJsonDto>> PreviewAsync(EntityImportDocument<MovementCategoryImportJsonDto> document, ImportExecutionOptions options, CancellationToken ct = default) =>
        new MovementCategoryImportPipeline(dbOptions, userService, logger).PreviewAsync(document, options, ct);

    public Task<EntityImportExecutionResult<MovementCategoryImportJsonDto>> ExecuteAsync(EntityImportDocument<MovementCategoryImportJsonDto> document, ImportExecutionOptions options,
        IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        new MovementCategoryImportPipeline(dbOptions, userService, logger).ExecuteAsync(document, options, selectedItemIds, ct);

    private sealed class MovementCategoryImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveEntityImport<MovementCategory, MovementCategoryImportJsonDto>(dbOptions, userService, logger)
    {
        protected override string EntityName => "Movement category";
        protected override BaseJsonImportFactory<MovementCategory, MovementCategoryImportJsonDto> CreateFactory() => new JsonMovementCategoryImportFactory(UserService, null);
        protected override EntityImportIdentity Identity(MovementCategoryImportJsonDto dto) => new(dto.Id, dto.Name, dto.NameKey, dto.Action);

        // The legacy export DTO omits origin and ownership, so resolved previews supply the actual entity values.
        protected override MovementCategoryImportJsonDto ToDto(MovementCategory entity) => new()
        {
            Id = entity.Id.Value,
            Name = entity.Name,
            NameKey = entity.NameKey,
            BaseMovementCategory = entity.BaseMovementCategory,
            Description = DescriptionImportJsonDto.FromDescription(entity.Description),
            Origin = entity.Ownership.Origin,
            OwnerUserId = entity.Ownership.OwnerUserId?.Value,
            VisibilityScope = entity.Visibility.Scope
        };

        protected override Task<MovementCategory?> FindByNameAsync(PRLabPgDBContext db, string nameKey, bool track, CancellationToken ct) =>
            (track ? db.MovementCategories.ForFullWrite() : db.MovementCategories.ForFullRead()).SingleOrDefaultAsync(entity => entity.NameKey == nameKey, ct);
        protected override Task<MovementCategory?> FindByIdAsync(PRLabPgDBContext db, Guid id, bool track, CancellationToken ct) =>
            (track ? db.MovementCategories.ForFullWrite() : db.MovementCategories.ForFullRead()).SingleOrDefaultAsync(entity => entity.Id == MovementCategoryId.FromGuid(id), ct);
        protected override EntityImportStatus DetermineAndApply(EntityImportCandidate<MovementCategory> item, MovementCategory? existing, Func<User> seedUser) =>
            MovementCategoryImportUpsert.DetermineAndApply(item, existing, seedUser, compareDescription: true);
        protected override Task<EntityImportStatus> ApplyAsync(PRLabPgDBContext db, EntityImportCandidate<MovementCategory> item, MovementCategory? existing, Func<User> seedUser, CancellationToken ct) =>
            MovementCategoryImportUpsert.ApplyAsync(db, item, existing, seedUser, compareDescription: true, ct);

        protected override IReadOnlyList<string> FindEntityChangedFields(MovementCategoryImportJsonDto before, MovementCategoryImportJsonDto after) =>
            before.BaseMovementCategory == after.BaseMovementCategory ? [] : [nameof(MovementCategory.BaseMovementCategory)];
    }
}
