using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.EntityImport;

using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Features.Muscle;

public sealed class MuscleImportRequestHandler(
    IMuscleImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewMuscleImportQuery, Result<MuscleImportPreviewResult>>,
    IRequestHandler<ExecuteMuscleImportCommand, Result<MuscleImportBatchResult>>
{
    public async Task<Result<MuscleImportPreviewResult>> Handle(PreviewMuscleImportQuery request, CancellationToken cancellationToken)
    {
        var (error, options) = await EntityImportRequestPolicy.ResolveAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MuscleImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, options!, cancellationToken);
        return Result<MuscleImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<MuscleImportBatchResult>> Handle(ExecuteMuscleImportCommand request, CancellationToken cancellationToken)
    {
        var (error, options) = await EntityImportRequestPolicy.ResolveAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<MuscleImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, options!, request.SelectedItemIds, cancellationToken);
        return Result<MuscleImportBatchResult>.SuccessResult(result);
    }

}
