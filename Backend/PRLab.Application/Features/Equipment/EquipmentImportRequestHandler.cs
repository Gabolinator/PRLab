using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.SeedImport;

namespace PRLab.Application.Features.Equipment;

public sealed class EquipmentImportRequestHandler(
    IEquipmentImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewEquipmentImportQuery, Result<EquipmentImportPreviewResult>>,
    IRequestHandler<ExecuteEquipmentImportCommand, Result<EquipmentImportBatchResult>>
{
    public async Task<Result<EquipmentImportPreviewResult>> Handle(PreviewEquipmentImportQuery request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<EquipmentImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), cancellationToken);
        return Result<EquipmentImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<EquipmentImportBatchResult>> Handle(ExecuteEquipmentImportCommand request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<EquipmentImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), request.SelectedItemIds, cancellationToken);
        return Result<EquipmentImportBatchResult>.SuccessResult(result);
    }

}
