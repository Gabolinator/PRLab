using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.SeedImport;

internal static class SeedImportRequestPolicy
{
    public static SeedExecutionOptions ResolveOptions(SeedImportMode mode) => mode switch
    {
        SeedImportMode.RespectSeedActions => SeedExecutionOptions.Default,
        SeedImportMode.CreateOrUpdate => new SeedExecutionOptions { ActionOverride = SeedAction.CreateOrUpdate },
        SeedImportMode.FullReseed => SeedExecutionOptions.FullReseed,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static async Task<ApplicationError?> ValidateAsync(ICurrentUserService userService, SeedImportMode mode, CancellationToken ct)
    {
        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(ct) : null;
        if (user is null)
        {
            return new ApplicationError(ApplicationErrorKind.Unauthorized);
        }

        if (user.Role != UserRole.Admin)
        {
            return new ApplicationError(ApplicationErrorKind.Forbidden);
        }

        return Enum.IsDefined(mode) ? null : ApplicationError.Validation("mode", "Unknown seed import mode.");
    }
}
