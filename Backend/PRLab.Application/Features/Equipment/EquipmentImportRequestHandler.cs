using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Equipment;

public sealed class EquipmentImportRequestHandler(
    IEquipmentImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewEquipmentImportQuery, Result<EquipmentImportPreviewResult>>,
    IRequestHandler<ExecuteEquipmentImportCommand, Result<EquipmentImportBatchResult>>
{
    public async Task<Result<EquipmentImportPreviewResult>> Handle(PreviewEquipmentImportQuery request, CancellationToken cancellationToken)
    {
        var error = await ValidateAsync(request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<EquipmentImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, ResolveOptions(request.Mode), cancellationToken);
        return Result<EquipmentImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<EquipmentImportBatchResult>> Handle(ExecuteEquipmentImportCommand request, CancellationToken cancellationToken)
    {
        var error = await ValidateAsync(request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<EquipmentImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, ResolveOptions(request.Mode), request.SelectedItemIds, cancellationToken);
        return Result<EquipmentImportBatchResult>.SuccessResult(result);
    }

    private static SeedExecutionOptions ResolveOptions(SeedImportMode mode) => mode switch
    {
        SeedImportMode.RespectSeedActions => SeedExecutionOptions.Default,
        SeedImportMode.CreateOrUpdate => new SeedExecutionOptions { ActionOverride = SeedAction.CreateOrUpdate },
        SeedImportMode.FullReseed => SeedExecutionOptions.FullReseed,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    private async Task<ApplicationError?> ValidateAsync(SeedImportMode mode, CancellationToken ct)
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
