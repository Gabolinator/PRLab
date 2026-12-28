using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.EntityExport;

public static class SelectedEntityExport
{
    public static async Task<Result<EntityExportDocument>> ExecuteAsync<TEntity, TId>(
        IReadOnlyCollection<TId> ids,
        Func<TId, Guid> toGuid,
        Func<TId, CancellationToken, Task<TEntity?>> load,
        ICurrentUserService userService,
        ISelectedEntityExporter<TEntity> exporter,
        string validationField,
        string validationMessage,
        CancellationToken ct)
        where TEntity : class => await ExecuteAsync(ids, toGuid, load, userService,
            async (entities, token) => new EntityExportDocument(exporter.ImportFileName, await exporter.ExportJsonAsync(entities, token)),
            validationField, validationMessage, ct);

    public static async Task<Result<EntityExportDocument>> ExecuteAsync<TEntity, TId>(
        IReadOnlyCollection<TId> ids,
        Func<TId, Guid> toGuid,
        Func<TId, CancellationToken, Task<TEntity?>> load,
        ICurrentUserService userService,
        Func<IReadOnlyCollection<TEntity>, CancellationToken, Task<EntityExportDocument>> convert,
        string validationField,
        string validationMessage,
        CancellationToken ct)
        where TEntity : class
    {
        if (ids.Count == 0 || ids.Any(id => toGuid(id) == Guid.Empty))
        {
            return Result<EntityExportDocument>.Failure(ApplicationError.Validation(validationField, validationMessage));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(ct) : null;
        if (user is null)
        {
            return Result<EntityExportDocument>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var entities = new List<TEntity>();
        foreach (var id in ids.Distinct())
        {
            var entity = await load(id, ct);
            if (entity is null || !CanRead(entity, user))
            {
                return Result<EntityExportDocument>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
            }

            entities.Add(entity);
        }

        return Result<EntityExportDocument>.SuccessResult(await convert(entities, ct));
    }

    internal static bool CanRead<TEntity>(TEntity entity, User user) =>
        user.Role == UserRole.Admin ||
        entity is not IOwnedData owned ||
        owned.Ownership.IsOwnedBy(user) ||
        entity is IVisibilityScoped visible && visible.Visibility.IsVisibleToUser(user.Id);
}
