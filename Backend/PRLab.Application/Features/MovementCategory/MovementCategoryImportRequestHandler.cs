using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.SeedImport;

using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Features.MovementCategory;

public sealed class MovementCategoryImportRequestHandler(
    IMovementCategoryImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewMovementCategoryImportQuery, Result<MovementCategoryImportPreviewResult>>,
    IRequestHandler<ExecuteMovementCategoryImportCommand, Result<MovementCategoryImportBatchResult>>
{
    public async Task<Result<MovementCategoryImportPreviewResult>> Handle(PreviewMovementCategoryImportQuery request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MovementCategoryImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), cancellationToken);
        return Result<MovementCategoryImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<MovementCategoryImportBatchResult>> Handle(ExecuteMovementCategoryImportCommand request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MovementCategoryImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), request.SelectedItemIds, cancellationToken);
        return Result<MovementCategoryImportBatchResult>.SuccessResult(result);
    }

}
