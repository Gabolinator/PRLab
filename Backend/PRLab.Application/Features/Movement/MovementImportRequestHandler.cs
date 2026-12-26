using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.EntityImport;

using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Features.Movement;

public sealed class MovementImportRequestHandler(
    IMovementImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewMovementImportQuery, Result<MovementImportPreviewResult>>,
    IRequestHandler<ExecuteMovementImportCommand, Result<MovementImportBatchResult>>
{
    public async Task<Result<MovementImportPreviewResult>> Handle(PreviewMovementImportQuery request, CancellationToken cancellationToken)
    {
        var (error, options) = await EntityImportRequestPolicy.ResolveAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MovementImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, options!, cancellationToken);
        return Result<MovementImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<MovementImportBatchResult>> Handle(ExecuteMovementImportCommand request, CancellationToken cancellationToken)
    {
        var (error, options) = await EntityImportRequestPolicy.ResolveAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MovementImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, options!, request.SelectedItemIds, cancellationToken);
        return Result<MovementImportBatchResult>.SuccessResult(result);
    }

}
