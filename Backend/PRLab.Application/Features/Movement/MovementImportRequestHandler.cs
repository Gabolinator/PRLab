using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.SeedImport;

using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Features.Movement;

public sealed class MovementImportRequestHandler(
    IMovementImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewMovementImportQuery, Result<MovementImportPreviewResult>>,
    IRequestHandler<ExecuteMovementImportCommand, Result<MovementImportBatchResult>>
{
    public async Task<Result<MovementImportPreviewResult>> Handle(PreviewMovementImportQuery request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MovementImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), cancellationToken);
        return Result<MovementImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<MovementImportBatchResult>> Handle(ExecuteMovementImportCommand request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MovementImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), request.SelectedItemIds, cancellationToken);
        return Result<MovementImportBatchResult>.SuccessResult(result);
    }

}
