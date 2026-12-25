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

public sealed class MovementCategoryInteractiveImport(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
{
    private readonly MovementCategoryImportPipeline pipeline = new(dbOptions, userService, logger);

    public Task<SeedImportPreview<MovementCategorySeedJsonDto>> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct = default) =>
        pipeline.PreviewAsync(json, options, ct);

    public Task<SeedImportExecutionResult<MovementCategorySeedJsonDto>> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> selectedItemIds, CancellationToken ct = default) =>
        pipeline.ExecuteAsync(json, options, selectedItemIds, ct);

    private sealed class MovementCategoryImportPipeline(DbContextOptions<PRLabPgDBContext> dbOptions, ISystemUserProvider userService, IAppLogger logger)
        : InteractiveSeedImport<MovementCategory, MovementCategorySeedJsonDto>(dbOptions, userService, logger)
    {
        protected override string EntityName => "Movement category";
        protected override BaseJsonSeedFactory<MovementCategory, MovementCategorySeedJsonDto> CreateFactory(ISeedJsonSource source) => new JsonMovementCategorySeedFactory(UserService, source);
        protected override SeedImportIdentity Identity(MovementCategorySeedJsonDto dto) => new(dto.Id, dto.Name, dto.NameKey, dto.Action);

        // The legacy export DTO omits origin and ownership, so resolved previews supply the actual entity values.
        protected override MovementCategorySeedJsonDto ToDto(MovementCategory entity) => new()
        {
            Id = entity.Id.Value,
            Name = entity.Name,
            NameKey = entity.NameKey,
            BaseMovementCategory = entity.BaseMovementCategory,
            Description = DescriptionSeedJsonDto.FromDescription(entity.Description),
            Origin = entity.Ownership.Origin,
            OwnerUserId = entity.Ownership.OwnerUserId?.Value,
            VisibilityScope = entity.Visibility.Scope
        };

        protected override Task<MovementCategory?> FindExistingAsync(PRLabPgDBContext db, MovementCategory entity, bool track, CancellationToken ct) =>
            MovementCategorySeedUpsert.FindExistingAsync(db, entity, track, ct);
        protected override Task<bool> IdExistsAsync(PRLabPgDBContext db, Guid id, CancellationToken ct) =>
            db.MovementCategories.AnyAsync(entity => entity.Id == MovementCategoryId.FromGuid(id), ct);
        protected override SeedImportStatus DetermineAndApply(SeedItem<MovementCategory> item, MovementCategory? existing, Func<User> seedUser) =>
            MovementCategorySeedUpsert.DetermineAndApply(item, existing, seedUser, compareDescription: true);
        protected override Task<SeedImportStatus> ApplyAsync(PRLabPgDBContext db, SeedItem<MovementCategory> item, MovementCategory? existing, Func<User> seedUser, CancellationToken ct) =>
            MovementCategorySeedUpsert.ApplyAsync(db, item, existing, seedUser, compareDescription: true, ct);

        protected override IReadOnlyList<string> FindEntityChangedFields(MovementCategorySeedJsonDto before, MovementCategorySeedJsonDto after) =>
            before.BaseMovementCategory == after.BaseMovementCategory ? [] : [nameof(MovementCategory.BaseMovementCategory)];
    }
}
