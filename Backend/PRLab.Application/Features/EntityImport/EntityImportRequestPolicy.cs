using PRLab.Application.Models.Import;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.EntityImport;

internal static class EntityImportRequestPolicy
{
    public static ImportExecutionOptions ResolveOptions(EntityImportMode mode) => mode switch
    {
        EntityImportMode.RespectDocumentOperations => ImportExecutionOptions.Default,
        EntityImportMode.CreateOrUpdate => new ImportExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate },
        EntityImportMode.FullReseed => ImportExecutionOptions.FullReseed,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static async Task<(ApplicationError? Error, ImportExecutionOptions? Options)> ResolveAsync(ICurrentUserService userService, EntityImportMode mode, CancellationToken ct)
    {
        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(ct) : null;
        if (user is null)
        {
            return (new ApplicationError(ApplicationErrorKind.Unauthorized), null);
        }

        if (user.Role != UserRole.Admin)
        {
            return (new ApplicationError(ApplicationErrorKind.Forbidden), null);
        }

        return Enum.IsDefined(mode)
            ? (null, ResolveOptions(mode) with { Actor = user })
            : (ApplicationError.Validation("mode", "Unknown import mode."), null);
    }
}
